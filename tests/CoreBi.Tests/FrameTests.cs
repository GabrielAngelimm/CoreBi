using System.Diagnostics;
using System.Runtime.InteropServices;
using CoreBi.Engine.Games;
using Microsoft.Diagnostics.Tracing.Session;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;

internal static partial class Program
{
    private static void FrameTests()
    {
        Check("FPS: test presents, failed presents and lost stops follow PresentMon", () =>
        {
            using var frames = new FrameMonitor();
            const int pid = 999998, thread = 7;
            double t = 0;
            for (int i = 0; i < 180; i++, t += 1000.0 / 60)
            {
                // Um frame real e, logo depois, o Present de teste que o jogo usa para saber se a janela está visível.
                frames.OnPresentStart(pid, thread, dxgi: true, swapChain: 1, flags: 0, t);
                frames.OnPresentStop(thread, dxgi: true, result: 0);
                frames.OnPresentStart(pid, thread, dxgi: true, swapChain: 1, flags: FrameMonitor.DxgiPresentTest, t + 0.2);
                frames.OnPresentStop(thread, dxgi: true, result: 0);
            }
            var stats = frames.GetStats(pid);
            Require(stats != null && Math.Abs(stats.Fps - 60) < 0.01, $"Test presents counted: {stats?.Fps}");
            Require(Math.Abs(stats!.Low1Fps - 60) < 0.5, $"1% low broken by test presents: {stats.Low1Fps}");

            // DXGI_ERROR_WAS_STILL_DRAWING (DO_NOT_WAIT): a chamada falhou e o jogo repete o Present; não é frame.
            frames.OnPresentStart(pid, thread, true, 1, 0, t);
            frames.OnPresentStop(thread, true, 0x887A000A);
            // DXGI_STATUS_OCCLUDED é sucesso: o PresentMon conta como apresentado (descartado pela composição).
            frames.OnPresentStart(pid, thread, true, 1, 0, t + 1);
            frames.OnPresentStop(thread, true, 0x087A0001);
            // Fim perdido: o próximo início da mesma thread conta o anterior, para a perda de eventos não zerar o FPS.
            frames.OnPresentStart(pid, thread, true, 1, 0, t + 2);
            frames.OnPresentStart(pid, thread, true, 1, 0, t + 3);
            frames.OnPresentStop(thread, true, null);
            var counters = frames.GetCounters(pid);
            Require(counters is { Counted: 183, TestSkipped: 180, FailedSkipped: 1, MissingStop: 1, Streams: 1 }, $"Counters: {counters}");

            // HRESULT chega como int negativo pelo parser; ponteiro como IntPtr ou ulong.
            Require(FrameMonitor.Bits(unchecked((int)0x887A000A)) == 0x887A000A && FrameMonitor.Bits((IntPtr)0x1234) == 0x1234
                && FrameMonitor.Bits(0xFFFF_8000_0000_1000UL) == 0xFFFF_8000_0000_1000UL, "Payload bits");
            var payload = new byte[16];
            BitConverter.GetBytes(0x0000_7FF6_1234_5678UL).CopyTo(payload, 0);
            BitConverter.GetBytes(1u).CopyTo(payload, 8);
            var handle = GCHandle.Alloc(payload, GCHandleType.Pinned);
            try
            {
                FrameMonitor.ReadStartPayload(handle.AddrOfPinnedObject(), payload.Length, 8, out ulong swapChain, out uint flags);
                Require(swapChain == 0x0000_7FF6_1234_5678UL && flags == 1, $"Raw payload: {swapChain:X} {flags}");
                FrameMonitor.ReadStartPayload(handle.AddrOfPinnedObject(), 4, 8, out swapChain, out flags);
                Require(swapChain == 0 && flags == 0, "Short payload must not be read");
            }
            finally { handle.Free(); }
            return new { stats.Fps, stats.Low1Fps, counters };
        });

        const string realName = "FPS: real DXGI swapchains through ETW count each frame once";
        if (TraceEventSession.IsElevated() != true)
        {
            Skip(realName, "ETW precisa de administrador");
            return;
        }
        Check(realName, RealDxgiPresents);
    }

    /// <summary>
    /// Duas swapchains D3D11 (WARP) em janelas ocultas, como um jogo com uma segunda superfície, e um Present de teste
    /// depois de cada frame. A captura ETW real tem de dar o ritmo da swapchain principal, não a soma. Nada aparece na
    /// tela: as janelas nunca são exibidas e não roubam o foco.
    /// </summary>
    private static object RealDxgiPresents()
    {
        using var frames = new FrameMonitor();
        frames.Start();
        Require(frames.Running, "ETW session did not start: " + frames.Error);
        IntPtr first = CreateWindowExW(0, "STATIC", "CoreBi FPS A", 0, 0, 0, 320, 240, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        IntPtr second = CreateWindowExW(0, "STATIC", "CoreBi FPS B", 0, 0, 0, 320, 240, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        try
        {
            Require(first != IntPtr.Zero && second != IntPtr.Zero, "Hidden windows");
            D3D11.D3D11CreateDevice(null, DriverType.Warp, DeviceCreationFlags.BgraSupport,
                new[] { FeatureLevel.Level_11_0 }, out ID3D11Device device, out ID3D11DeviceContext context).CheckError();
            using (device)
            using (context)
            using (var factory = DXGI.CreateDXGIFactory1<IDXGIFactory2>())
            {
                var desc = new SwapChainDescription1(320, 240, Format.B8G8R8A8_UNorm, false, Usage.RenderTargetOutput, 2,
                    Scaling.Stretch, SwapEffect.FlipDiscard, AlphaMode.Ignore, SwapChainFlags.None);
                using var main = factory.CreateSwapChainForHwnd(device, first, desc);
                using var extra = factory.CreateSwapChainForHwnd(device, second, desc);

                Thread.Sleep(1000); // a sessão ETW leva um instante para começar a entregar eventos
                var real = new List<double>();
                var clock = Stopwatch.StartNew();
                while (clock.Elapsed < TimeSpan.FromSeconds(4))
                {
                    main.Present(0, PresentFlags.None);
                    real.Add(clock.Elapsed.TotalMilliseconds);
                    main.Present(0, PresentFlags.Test);
                    extra.Present(0, PresentFlags.None);
                    Thread.Sleep(15);
                }
                double last = real[^1];
                int firstIndex = real.FindIndex(x => x >= last - 1000);
                double expected = (real.Count - 1 - firstIndex) * 1000 / (last - real[firstIndex]);

                // O ETW em tempo real entrega com até ~1 s de atraso: espera o último segundo chegar inteiro.
                FrameStats? stats = null;
                FrameCounters? counters = null;
                var wait = Stopwatch.StartNew();
                while (wait.Elapsed < TimeSpan.FromSeconds(4))
                {
                    counters = frames.GetCounters(Environment.ProcessId);
                    if (counters != null && counters.Counted >= real.Count * 2 - 4)
                    {
                        stats = frames.GetStats(Environment.ProcessId);
                        break;
                    }
                    Thread.Sleep(100);
                }
                Require(stats != null, $"No frames measured; counters {counters}; presented {real.Count} per swapchain");
                Require(counters!.Streams == 2, $"Swapchains not told apart: {counters}");
                Require(counters.TestSkipped >= real.Count - 4, $"Test presents counted: {counters}");
                double ratio = stats!.Fps / expected;
                Require(ratio is > 0.8 and < 1.25, $"Measured {stats.Fps:0.0} FPS for {expected:0.0} real ({ratio:0.00}x); counters {counters}");
                return new { measured = Math.Round(stats.Fps, 1), expected = Math.Round(expected, 1), counters };
            }
        }
        finally
        {
            if (first != IntPtr.Zero) DestroyWindow(first);
            if (second != IntPtr.Zero) DestroyWindow(second);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowExW(uint exStyle, string className, string windowName, uint style, int x, int y,
        int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hwnd);
}
