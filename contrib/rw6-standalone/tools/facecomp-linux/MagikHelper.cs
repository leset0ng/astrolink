using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using XiaomiWatch.Common;

namespace MiWatchCompiler.Helpers
{
    // Linux 下的纯托管实现：替代原 Magick.NET（需 Windows 原生库/WPF）。
    // 只覆盖表盘编译需要的 PNG 读取与像素字节输出（BGRA / RGBA 8bit）。
    internal class MagikHelper
    {
        private static byte[] DecodePng(string path, out int width, out int height)
        {
            byte[] png = File.ReadAllBytes(path);
            if (png.Length < 33 || png[0] != 0x89 || png[1] != 0x50 || png[2] != 0x4E || png[3] != 0x47)
                throw new Exception("not a PNG: " + path);
            int w = 0, h = 0, bitDepth = 0, colorType = 0, interlace = 0;
            var idat = new MemoryStream();
            int p = 8;
            while (p + 8 <= png.Length)
            {
                int len = (png[p] << 24) | (png[p + 1] << 16) | (png[p + 2] << 8) | png[p + 3];
                string type = System.Text.Encoding.ASCII.GetString(png, p + 4, 4);
                int data = p + 8;
                if (type == "IHDR")
                {
                    w = (png[data] << 24) | (png[data + 1] << 16) | (png[data + 2] << 8) | png[data + 3];
                    h = (png[data + 4] << 24) | (png[data + 5] << 16) | (png[data + 6] << 8) | png[data + 7];
                    bitDepth = png[data + 8];
                    colorType = png[data + 9];
                    interlace = png[data + 12];
                }
                else if (type == "IDAT")
                {
                    idat.Write(png, data, len);
                }
                else if (type == "IEND") break;
                p = data + len + 4;
            }
            if (bitDepth != 8 || interlace != 0 || (colorType != 6 && colorType != 2))
                throw new Exception("unsupported PNG format: bitDepth=" + bitDepth + " colorType=" + colorType + " interlace=" + interlace);
            int channels = colorType == 6 ? 4 : 3;
            int stride = w * channels;
            idat.Position = 0;
            byte[] raw = new byte[(stride + 1) * h];
            using (var z = new ZLibStream(idat, CompressionMode.Decompress))
            {
                int off = 0;
                while (off < raw.Length)
                {
                    int n = z.Read(raw, off, raw.Length - off);
                    if (n <= 0) break;
                    off += n;
                }
            }
            byte[] cur = new byte[stride];
            byte[] prev = new byte[stride];
            byte[] rgba = new byte[w * h * 4];
            int rp = 0;
            for (int y = 0; y < h; y++)
            {
                byte filter = raw[rp++];
                for (int x = 0; x < stride; x++)
                {
                    int rawv = raw[rp++];
                    int a = x >= channels ? cur[x - channels] : 0;
                    int b = prev[x];
                    int c = x >= channels ? prev[x - channels] : 0;
                    int val;
                    switch (filter)
                    {
                        case 0: val = rawv; break;
                        case 1: val = rawv + a; break;
                        case 2: val = rawv + b; break;
                        case 3: val = rawv + ((a + b) >> 1); break;
                        case 4:
                            int pa = Math.Abs(b - c), pb = Math.Abs(a - c), pc = Math.Abs(a + b - 2 * c);
                            int pr = (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : c);
                            val = rawv + pr; break;
                        default: throw new Exception("bad PNG filter " + filter);
                    }
                    cur[x] = (byte)val;
                }
                for (int x = 0; x < w; x++)
                {
                    int ci = x * channels, di = (y * w + x) * 4;
                    if (channels == 4)
                    {
                        rgba[di] = cur[ci]; rgba[di + 1] = cur[ci + 1]; rgba[di + 2] = cur[ci + 2]; rgba[di + 3] = cur[ci + 3];
                    }
                    else
                    {
                        rgba[di] = cur[ci]; rgba[di + 1] = cur[ci + 1]; rgba[di + 2] = cur[ci + 2]; rgba[di + 3] = 255;
                    }
                }
                var t = prev; prev = cur; cur = t;
            }
            width = w; height = h;
            return rgba;
        }

        internal static byte[] GetBitmapFromPng(WatchType watchType, string imgFile, int fmt, out int width, out int height)
        {
            byte[] rgba = DecodePng(imgFile, out width, out height);
            byte[] outb = new byte[rgba.Length];
            bool rgbaOrder = (int)watchType == 10;
            for (int i = 0; i < rgba.Length; i += 4)
            {
                if (rgbaOrder)
                {
                    outb[i] = rgba[i]; outb[i + 1] = rgba[i + 1]; outb[i + 2] = rgba[i + 2]; outb[i + 3] = rgba[i + 3];
                }
                else
                {
                    outb[i] = rgba[i + 2]; outb[i + 1] = rgba[i + 1]; outb[i + 2] = rgba[i]; outb[i + 3] = rgba[i + 3];
                }
            }
            return outb;
        }

        internal static byte[] GetBitmapFromPngList(WatchType watchType, string[] imageList, int fmt, out int width, out int height)
        {
            using var ms = new MemoryStream();
            width = 0; height = 0;
            foreach (string f in imageList)
            {
                byte[] b = GetBitmapFromPng(watchType, f, fmt, out int w, out int h);
                if (width != 0 && (w != width || h != height)) throw new Exception("Error in imageList: images in list must have the same size");
                width = w; height = h;
                ms.Write(b, 0, b.Length);
            }
            return ms.ToArray();
        }

        internal static int GetBitmapWidth(string imgFile)
        {
            DecodePng(imgFile, out int w, out int h);
            return w;
        }

        internal static void ConvertImagesToMonoColor(string[] imageList) { }
        internal static void ApplyPreviewMask(WatchType watchType, string filename) { }
    }
}
