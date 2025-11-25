using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LutFilterApp.Services
{
    public class ImageProcessor
    {
        public WriteableBitmap ApplyLut(BitmapSource original, LutParser lut)
        {
            // Ensure we have a format we can work with (Bgra32 is standard for WPF)
            FormatConvertedBitmap converted = new FormatConvertedBitmap(original, PixelFormats.Bgra32, null, 0);
            
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            int stride = width * 4; // 4 bytes per pixel (BGRA)
            int byteCount = stride * height;
            
            byte[] pixels = new byte[byteCount];
            converted.CopyPixels(pixels, stride, 0);

            int lutSize = lut.Size;
            float maxIndex = lutSize - 1;

            Parallel.For(0, height, y =>
            {
                int rowStart = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int i = rowStart + x * 4;
                    
                    // BGRA
                    byte b = pixels[i];
                    byte g = pixels[i + 1];
                    byte r = pixels[i + 2];
                    // Alpha is at i+3, ignore for LUT but preserve it

                    // Normalize 0-1
                    float fr = r / 255f;
                    float fg = g / 255f;
                    float fb = b / 255f;

                    // Map to LUT coordinates
                    float lr = fr * maxIndex;
                    float lg = fg * maxIndex;
                    float lb = fb * maxIndex;

                    // Trilinear Interpolation
                    int r0 = (int)Math.Floor(lr);
                    int r1 = Math.Min(r0 + 1, lutSize - 1);
                    float dr = lr - r0;

                    int g0 = (int)Math.Floor(lg);
                    int g1 = Math.Min(g0 + 1, lutSize - 1);
                    float dg = lg - g0;

                    int b0 = (int)Math.Floor(lb);
                    int b1 = Math.Min(b0 + 1, lutSize - 1);
                    float db = lb - b0;

                    // Fetch corners
                    // LutData[r, g, b]
                    float[] c000 = lut.LutData[r0, g0, b0];
                    float[] c100 = lut.LutData[r1, g0, b0];
                    float[] c010 = lut.LutData[r0, g1, b0];
                    float[] c001 = lut.LutData[r0, g0, b1];
                    float[] c110 = lut.LutData[r1, g1, b0];
                    float[] c101 = lut.LutData[r1, g0, b1];
                    float[] c011 = lut.LutData[r0, g1, b1];
                    float[] c111 = lut.LutData[r1, g1, b1];

                    // Interpolate R
                    float r_c00 = Lerp(c000[0], c100[0], dr);
                    float r_c01 = Lerp(c001[0], c101[0], dr);
                    float r_c10 = Lerp(c010[0], c110[0], dr);
                    float r_c11 = Lerp(c011[0], c111[0], dr);
                    float r_c0 = Lerp(r_c00, r_c10, dg);
                    float r_c1 = Lerp(r_c01, r_c11, dg);
                    float r_final = Lerp(r_c0, r_c1, db);

                    // Interpolate G
                    float g_c00 = Lerp(c000[1], c100[1], dr);
                    float g_c01 = Lerp(c001[1], c101[1], dr);
                    float g_c10 = Lerp(c010[1], c110[1], dr);
                    float g_c11 = Lerp(c011[1], c111[1], dr);
                    float g_c0 = Lerp(g_c00, g_c10, dg);
                    float g_c1 = Lerp(g_c01, g_c11, dg);
                    float g_final = Lerp(g_c0, g_c1, db);

                    // Interpolate B
                    float b_c00 = Lerp(c000[2], c100[2], dr);
                    float b_c01 = Lerp(c001[2], c101[2], dr);
                    float b_c10 = Lerp(c010[2], c110[2], dr);
                    float b_c11 = Lerp(c011[2], c111[2], dr);
                    float b_c0 = Lerp(b_c00, b_c10, dg);
                    float b_c1 = Lerp(b_c01, b_c11, dg);
                    float b_final = Lerp(b_c0, b_c1, db);

                    pixels[i] = Clamp(b_final * 255f);
                    pixels[i + 1] = Clamp(g_final * 255f);
                    pixels[i + 2] = Clamp(r_final * 255f);
                }
            });

            WriteableBitmap result = new WriteableBitmap(width, height, original.DpiX, original.DpiY, PixelFormats.Bgra32, null);
            result.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
            
            return result;
        }

        private float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        private byte Clamp(float val)
        {
            if (val < 0) return 0;
            if (val > 255) return 255;
            return (byte)val;
        }
    }
}

