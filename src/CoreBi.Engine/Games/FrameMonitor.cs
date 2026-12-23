using System.Diagnostics;
using System.Runtime.InteropServices;
using CoreBi.Engine.Infrastructure;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace CoreBi.Engine.Games;

public sealed record FrameStats(int ProcessId, string ProcessName, double Fps, double FrameTimeMs, double Low1Fps,
                                IReadOnlyList<double> RecentFrameTimes);

/// <summary>Contadores de uma captura, para o log e os testes: o que entrou na conta e o que foi descartado.</summary>
public sealed record FrameCounters(int Counted, int TestSkipped, int FailedSkipped, int MissingStop, int RawDecoded, int Streams);

/// <summary>
/// Mede o FPS de qualquer processo sem injetar código, escutando via ETW os eventos Present de DXGI (DirectX 10/11/12)
/// e Direct3D 9. Jogos Vulkan/OpenGL aparecem quando apresentam via DXGI.
/// Segue as regras do PresentMon (Intel): cada Present é medido pelo início da chamada, só conta depois do fim dela
/// e com sucesso, ignora o Present de teste (DXGI_PRESENT_TEST, que não mostra frame) e separa as swapchains, medindo só
/// a mais ativa do processo. Sem isso, um jogo com duas swapchains ou um Present de teste por frame aparece com o dobro.
/// </summary>
public sealed class FrameMonitor : IDisposable
{
    private const string SessionPrefix = "CoreBi-Frames-";
    private readonly string _sessionName = $"{SessionPrefix}{Environment.ProcessId}-{Guid.NewGuid():N}";
    private static readonly Guid DxgiProvider = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
    private static readonly Guid D3D9Provider = new("783ACA0A-790E-4D7F-8451-AA850511C6B9");
    // IDs e palavras-chave do manifesto, os mesmos que o PresentMon liga (PresentData/ETW/Microsoft_Windows_DXGI.h e _D3D9.h).
    private const int DxgiPresentStart = 42, DxgiPresentStop = 43, DxgiMpoStart = 55, DxgiMpoStop = 56;
    private const int D3D9PresentStart = 1, D3D9PresentStop = 2;
    private const ulong PresentKeywords = 0x8000000000000002;
    internal const uint DxgiPresentTest = 0x1;
    private const double HistoryMs = 10_000;
    private const double LogEverySeconds = 60;

    private TraceEventSession? _session;
    private readonly object _sessionLock = new();
    private bool _disposed;
    private Thread? _thread;
    private readonly object _lock = new();

    private sealed class PresentStream
    {
        public Queue<double> Times { get; } = new();
        public double Last { get; set; } = double.NegativeInfinity;
    }

    /// <summary>Present iniciado e ainda sem o evento de fim, por thread e runtime (o fim vem na mesma thread).</summary>
    private readonly record struct PendingPresent(int Pid, ulong SwapChain, double Start);

    private sealed class ProcessCounters
    {
        public int Counted, TestSkipped, FailedSkipped, MissingStop, RawDecoded;
        public long LoggedAt = Stopwatch.GetTimestamp();
        public bool Logged;
    }

    private readonly Dictionary<int, Dictionary<ulong, PresentStream>> _presents = new();
    private readonly Dictionary<(int Thread, bool Dxgi), PendingPresent> _pending = new();
    private readonly Dictionary<int, ProcessCounters> _counters = new();
    private readonly Dictionary<int, long> _lastSeen = new();
    private readonly Dictionary<int, (string Name, long CheckedAt)> _nameCache = new();
    private long _lastCleanup;

    public bool Running => _thread?.IsAlive == true;
    public string? Error { get; private set; }

    public void Start()
    {
        lock (_sessionLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Running) return;
            try
            {
                StopOrphanSessions();
                var session = new TraceEventSession(_sessionName, TraceEventSessionOptions.Create) { StopOnDispose = true };
                _session = session;
                _session.EnableProvider(DxgiProvider, TraceEventLevel.Informational, PresentKeywords, null);
                _session.EnableProvider(D3D9Provider, TraceEventLevel.Informational, PresentKeywords, null);
                // O parser dinâmico decodifica os campos pelo manifesto do Windows (TDH). Só AllEvents, sem parser, entrega
                // o evento sem campos: a swapchain e as flags ficavam desconhecidas e tudo do processo era somado.
                // O que o parser não decodificar chega por UnhandledEvents e é lido pelo layout do manifesto.
                _session.Source.Dynamic.All += OnEvent;
                _session.Source.UnhandledEvents += OnEvent;
                _thread = new Thread(() =>
                {
                    try { session.Source.Process(); }
                    catch (Exception ex) { if (ReferenceEquals(_session, session)) Error = ex.Message; }
                })
                { IsBackground = true, Name = "ETW frames" };
                Error = null;
                _thread.Start();
            }
            catch (Exception ex)
            {
                Error = ex.Message;
                _session?.Dispose();
                _session = null;
            }
        }
    }

    /// <summary>
    /// A sessão ETW é da máquina, não do processo: se o CoreBi fechar à força, ela segue ligada até reiniciar o Windows,
    /// que aceita só 64 sessões. Para as sobras de execuções anteriores cujo processo já não existe. Os PIDs vêm de um
    /// retrato do sistema, sem abrir handle de nenhum processo (anticheat).
    /// </summary>
    private static void StopOrphanSessions()
    {
        try
        {
            var names = TraceEventSession.GetActiveSessionNames().Where(n => n.StartsWith(SessionPrefix, StringComparison.Ordinal)).ToList();
            if (names.Count == 0) return;
            var alive = new HashSet<int>();
            foreach (var process in Process.GetProcesses())
                using (process) alive.Add(process.Id);
            foreach (string name in names)
            {
                string pid = name[SessionPrefix.Length..].Split('-')[0];
                if (int.TryParse(pid, out int id) && !alive.Contains(id))
                    using (var orphan = TraceEventSession.GetActiveSession(name)) orphan?.Stop(noThrow: true);
            }
        }
        catch (Exception ex) { DiagnosticLog.Write("frames.orphans", ex); }
    }

    private void OnEvent(TraceEvent e)
    {
        if (_session == null) return;
        int id = (int)e.ID;
        bool dxgi = e.ProviderGuid == DxgiProvider;
        if (!dxgi && e.ProviderGuid != D3D9Provider) return;
        bool start = dxgi ? id is DxgiPresentStart or DxgiMpoStart : id == D3D9PresentStart;
        bool stop = dxgi ? id is DxgiPresentStop or DxgiMpoStop : id == D3D9PresentStop;
        if (!start && !stop) return;

        bool raw = e.PayloadNames.Length == 0;
        if (start)
        {
            ulong swapChain;
            uint flags;
            if (raw)
            {
                // Layout do manifesto: ponteiro da swapchain e, em seguida, Flags (uint32). O MPO não tem esse layout conferido.
                ReadStartPayload(e.DataStart, e.EventDataLength, e.PointerSize, out swapChain, out flags);
                if (dxgi && id == DxgiMpoStart) flags = 0;
            }
            else
            {
                swapChain = Bits(Field(e, dxgi ? "pIDXGISwapChain" : "pSwapchain"));
                flags = (uint)Bits(Field(e, "Flags"));
            }
            OnPresentStart(e.ProcessID, e.ThreadID, dxgi, swapChain, dxgi ? flags : 0, e.TimeStampRelativeMSec, raw);
        }
        else
        {
            uint? result = raw
                ? e.EventDataLength >= 4 ? unchecked((uint)Marshal.ReadInt32(e.DataStart)) : null
                : Field(e, "Result") is { } value ? (uint)Bits(value) : null;
            OnPresentStop(e.ThreadID, dxgi, result);
        }
    }

    private static object? Field(TraceEvent e, string name)
    {
        try { return e.PayloadByName(name); }
        catch (Exception) { return null; }
    }

    /// <summary>Valor inteiro do campo como bits, sem estourar em HRESULT negativo nem em ponteiro de 64 bits.</summary>
    internal static ulong Bits(object? value) => value switch
    {
        IntPtr p => unchecked((ulong)p.ToInt64()),
        UIntPtr p => p.ToUInt64(),
        ulong u => u,
        long l => unchecked((ulong)l),
        uint u => u,
        int i => unchecked((uint)i),
        ushort u => u,
        short s => unchecked((ushort)s),
        byte b => b,
        _ => 0,
    };

    internal static void ReadStartPayload(IntPtr data, int length, int pointerSize, out ulong swapChain, out uint flags)
    {
        swapChain = 0;
        flags = 0;
        if (data == IntPtr.Zero || pointerSize is not (4 or 8) || length < pointerSize) return;
        swapChain = pointerSize == 8 ? unchecked((ulong)Marshal.ReadInt64(data)) : unchecked((uint)Marshal.ReadInt32(data));
        if (length >= pointerSize + 4) flags = unchecked((uint)Marshal.ReadInt32(data, pointerSize));
    }

    /// <summary>
    /// Início de um Present. O de teste é descartado já aqui. Se a thread ainda tinha um Present sem fim (evento perdido),
    /// ele conta como apresentado, para que uma perda de eventos não zere o FPS.
    /// </summary>
    internal void OnPresentStart(int pid, int thread, bool dxgi, ulong swapChain, uint flags, double t, bool raw = false)
    {
        PendingPresent? orphan = null;
        lock (_lock)
        {
            var counters = Counters(pid);
            if (raw) counters.RawDecoded++;
            var key = (thread, dxgi);
            if (_pending.Remove(key, out var previous))
            {
                orphan = previous;
                Counters(previous.Pid).MissingStop++;
            }
            if ((flags & DxgiPresentTest) != 0) counters.TestSkipped++;
            else _pending[key] = new PendingPresent(pid, swapChain, t);
        }
        if (orphan is { } lost) Count(lost);
    }

    /// <summary>Fim do Present: conta o frame se a chamada não falhou (HRESULT sem o bit de erro). Sem resultado legível, conta.</summary>
    internal void OnPresentStop(int thread, bool dxgi, uint? result)
    {
        PendingPresent present;
        lock (_lock)
        {
            if (!_pending.Remove((thread, dxgi), out present)) return;
            if (result is uint hr && (hr & 0x80000000) != 0)
            {
                Counters(present.Pid).FailedSkipped++;
                return;
            }
        }
        Count(present);
    }

    private void Count(PendingPresent present)
    {
        lock (_lock) Counters(present.Pid).Counted++;
        RecordPresent(present.Pid, present.SwapChain, present.Start);
    }

    private ProcessCounters Counters(int pid)
    {
        if (!_counters.TryGetValue(pid, out var counters)) _counters[pid] = counters = new ProcessCounters();
        return counters;
    }

    internal FrameCounters? GetCounters(int pid)
    {
        lock (_lock)
        {
            if (!_counters.TryGetValue(pid, out var c)) return null;
            int streams = _presents.TryGetValue(pid, out var s) ? s.Count : 0;
            return new FrameCounters(c.Counted, c.TestSkipped, c.FailedSkipped, c.MissingStop, c.RawDecoded, streams);
        }
    }

    internal void RecordPresent(int pid, ulong stream, double t)
    {
        lock (_lock)
        {
            if (!_presents.TryGetValue(pid, out var streams)) _presents[pid] = streams = new();
            if (!streams.TryGetValue(stream, out var history)) streams[stream] = history = new();
            if (t <= history.Last) return;
            var q = history.Times;
            q.Enqueue(t);
            history.Last = t;
            while (q.Count > 0 && q.Peek() < t - HistoryMs) q.Dequeue();
            // Com um único fluxo, ele é o que acabou de receber t: nada a remover, e evita alocar a cada evento ETW.
            if (streams.Count > 1)
                foreach (var old in streams.Where(x => x.Value.Last < t - HistoryMs).Select(x => x.Key).ToArray()) streams.Remove(old);
            _lastSeen[pid] = Stopwatch.GetTimestamp();
            if (Stopwatch.GetElapsedTime(_lastCleanup).TotalSeconds >= 10)
            {
                foreach (int old in _lastSeen.Where(x => Stopwatch.GetElapsedTime(x.Value).TotalSeconds > 10).Select(x => x.Key).ToArray())
                {
                    _lastSeen.Remove(old);
                    _presents.Remove(old);
                    _nameCache.Remove(old);
                    _counters.Remove(old);
                }
                // Um Present sem fim há mais de 2 s não vai mais terminar (thread encerrada ou evento perdido).
                foreach (var stale in _pending.Where(x => x.Value.Start < t - 2000).Select(x => x.Key).ToArray()) _pending.Remove(stale);
                _lastCleanup = Stopwatch.GetTimestamp();
            }
        }
    }

    /// <summary>Estatísticas do processo, ou null se ele não apresentou frames nos últimos 2 s.</summary>
    public FrameStats? GetStats(int pid)
    {
        double[] ts;
        lock (_lock)
        {
            if (!_presents.TryGetValue(pid, out var streams) || streams.Count == 0) return null;
            double newest = streams.Values.Max(s => s.Last);
            var q = streams.Values.OrderByDescending(s => s.Times.Count(t => t >= newest - 1000)).First().Times;
            if (q.Count < 3) return null;
            if (Stopwatch.GetElapsedTime(_lastSeen[pid]).TotalSeconds > 2) return null;
            ts = q.ToArray();
        }

        double last = ts[^1];
        var frameTimes = new List<double>(ts.Length);
        for (int i = 1; i < ts.Length; i++) frameTimes.Add(ts[i] - ts[i - 1]);

        // FPS do último segundo pelo relógio dos eventos (imune ao atraso de entrega do ETW).
        int first = Array.FindIndex(ts, x => x >= last - 1000);
        double span = last - ts[first];
        int frames = ts.Length - 1 - first;
        double fps = span > 0 ? frames * 1000 / span : 0;

        double low1 = FrameTimeStats.Low1Fps(frameTimes);
        var recent = frameTimes.Skip(Math.Max(0, frameTimes.Count - 120)).ToList();
        string name = ResolveProcessName(pid);
        LogSummary(pid, name, fps);
        return new FrameStats(pid, name, fps, fps > 0 ? 1000 / fps : 0, low1, recent);
    }

    /// <summary>
    /// Resumo no log local, 10 s depois dos primeiros frames de um jogo e a cada minuto: quantas swapchains ele usa e
    /// quantos Present ficaram fora da conta. É o que permite conferir, depois de jogar, por que o FPS saiu como saiu.
    /// </summary>
    private void LogSummary(int pid, string name, double fps)
    {
        string? line = null;
        lock (_lock)
        {
            if (!_counters.TryGetValue(pid, out var c)) return;
            double elapsed = Stopwatch.GetElapsedTime(c.LoggedAt).TotalSeconds;
            if (elapsed < (c.Logged ? LogEverySeconds : 10)) return;
            int streams = _presents.TryGetValue(pid, out var s) ? s.Count : 0;
            line = FormattableString.Invariant(
                $"{name} (PID {pid}): {fps:0} FPS, {streams} swapchain(s), contados {c.Counted}, teste ignorados {c.TestSkipped}, falhas {c.FailedSkipped}, sem fim {c.MissingStop}, sem campos {c.RawDecoded}");
            c.Logged = true;
            c.LoggedAt = Stopwatch.GetTimestamp();
        }
        DiagnosticLog.Note("frames.summary", line);
    }

    public FrameStats? GetForegroundStats() =>
        ForegroundWindow.TryGetForeignForeground(out _, out int pid) ? GetStats(pid) : null;

    /// <summary>
    /// Nome do programa medido. O jogo é identificado só pelo PID (eventos ETW e janela em primeiro plano), de propósito:
    /// o CoreBi roda ao lado de jogos online, e abrir um handle do jogo para ler descrição, ícone, módulos ou memória
    /// (MainModule, FileVersionInfo, ReadProcessMemory) pode chamar a atenção de anticheats. A única consulta é esta,
    /// de nome, que o .NET faz com o acesso mínimo (PROCESS_QUERY_LIMITED_INFORMATION) e que fica 5 s em cache.
    /// </summary>
    private string ResolveProcessName(int pid)
    {
        long now = Stopwatch.GetTimestamp();
        lock (_lock)
        {
            if (_nameCache.TryGetValue(pid, out var cached) && Stopwatch.GetElapsedTime(cached.CheckedAt, now).TotalSeconds < 5)
                return cached.Name;
        }
        string name;
        try { using var process = Process.GetProcessById(pid); name = process.ProcessName; }
        catch { name = $"PID {pid}"; }
        lock (_lock) _nameCache[pid] = (name, now);
        return name;
    }

    public void Stop()
    {
        lock (_sessionLock)
        {
            var session = _session;
            _session = null;
            var thread = _thread;
            try { session?.Source.StopProcessing(); } catch (Exception) { }
            try { session?.Dispose(); } catch (Exception ex) { DiagnosticLog.Write("frames.stop", ex); }
            if (thread != null && thread != Thread.CurrentThread && !thread.Join(3000))
                Error = "O coletor ETW ainda está encerrando.";
            if (thread?.IsAlive != true) _thread = null;
            lock (_lock) { _presents.Clear(); _lastSeen.Clear(); _nameCache.Clear(); _pending.Clear(); _counters.Clear(); }
        }
    }

    public void Dispose()
    {
        lock (_sessionLock) { if (_disposed) return; _disposed = true; }
        Stop();
    }
}
