using System.Runtime.InteropServices;
using ClassIsland.AdaptiveTheme.Native;

namespace ClassIsland.AdaptiveTheme.Services;

/// <summary>
/// 截一小块屏幕并算出平均亮度（0 全黑 ~ 1 全白）。
/// 做法：把目标区域用 StretchBlt 缩到 32x8 的 32 位 DIB，再逐像素求亮度。
/// 采样期间给主界面挂上 WDA_EXCLUDEFROMCAPTURE，让截屏里看不到自己，采完立刻摘掉。
/// </summary>
internal static class ScreenSampler
{
    private const int Columns = 32;
    private const int Rows = 8;

    public static double? SampleLuminance(int x, int y, int width, int height, IntPtr selfWindow, bool excludeSelf)
    {
        if (!OperatingSystem.IsWindows() || width <= 0 || height <= 0)
        {
            return null;
        }

        var affinityApplied = false;
        if (excludeSelf && selfWindow != IntPtr.Zero)
        {
            affinityApplied = NativeMethods.SetWindowDisplayAffinity(selfWindow, NativeMethods.WdaExcludeFromCapture);
        }

        var screenDc = IntPtr.Zero;
        var memoryDc = IntPtr.Zero;
        var dib = IntPtr.Zero;
        var previousObject = IntPtr.Zero;
        try
        {
            screenDc = NativeMethods.GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero)
            {
                return null;
            }

            memoryDc = NativeMethods.CreateCompatibleDC(screenDc);
            if (memoryDc == IntPtr.Zero)
            {
                return null;
            }

            var info = new NativeMethods.BitmapInfo
            {
                Header = new NativeMethods.BitmapInfoHeader
                {
                    Size = Marshal.SizeOf<NativeMethods.BitmapInfoHeader>(),
                    Width = Columns,
                    Height = -Rows, // 负数表示自上而下存储
                    Planes = 1,
                    BitCount = 32,
                    Compression = 0
                }
            };

            dib = NativeMethods.CreateDIBSection(memoryDc, ref info, 0, out var bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero)
            {
                return null;
            }

            previousObject = NativeMethods.SelectObject(memoryDc, dib);
            NativeMethods.SetStretchBltMode(memoryDc, NativeMethods.HalfTone);
            NativeMethods.SetBrushOrgEx(memoryDc, 0, 0, IntPtr.Zero);

            if (!NativeMethods.StretchBlt(memoryDc, 0, 0, Columns, Rows, screenDc, x, y, width, height,
                    NativeMethods.SrcCopy))
            {
                return null;
            }

            var buffer = new byte[Columns * Rows * 4];
            Marshal.Copy(bits, buffer, 0, buffer.Length);

            double sum = 0;
            for (var i = 0; i + 3 < buffer.Length; i += 4)
            {
                // 32 位 DIB 是 BGRA
                var b = buffer[i];
                var g = buffer[i + 1];
                var r = buffer[i + 2];
                sum += (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255.0;
            }

            return sum / (Columns * Rows);
        }
        catch
        {
            return null;
        }
        finally
        {
            if (previousObject != IntPtr.Zero && memoryDc != IntPtr.Zero)
            {
                NativeMethods.SelectObject(memoryDc, previousObject);
            }

            if (dib != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(dib);
            }

            if (memoryDc != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(memoryDc);
            }

            if (screenDc != IntPtr.Zero)
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }

            if (affinityApplied)
            {
                NativeMethods.SetWindowDisplayAffinity(selfWindow, NativeMethods.WdaNone);
            }
        }
    }
}
