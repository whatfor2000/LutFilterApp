using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace LutFilterApp.Services
{
    public class LutParser
    {
        public int Size { get; private set; }
        public float[,,][] LutData { get; private set; } // [r, g, b][rgb]

        public void Parse(string filePath)
        {
            var lines = File.ReadAllLines(filePath);
            var dataLines = new List<string>();

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("#"))
                    continue;

                if (trimmed.StartsWith("LUT_3D_SIZE"))
                {
                    var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 1 && int.TryParse(parts[1], out int size))
                    {
                        Size = size;
                        LutData = new float[Size, Size, Size][];
                    }
                }
                else if (trimmed.StartsWith("TITLE") || trimmed.StartsWith("DOMAIN_"))
                {
                    // Ignore metadata for now
                    continue;
                }
                else
                {
                    // Assume data line
                    dataLines.Add(trimmed);
                }
            }

            if (Size == 0)
                throw new Exception("LUT_3D_SIZE not found or invalid.");

            if (dataLines.Count != Size * Size * Size)
                throw new Exception($"Expected {Size * Size * Size} data points, found {dataLines.Count}.");

            int index = 0;
            for (int b = 0; b < Size; b++)
            {
                for (int g = 0; g < Size; g++)
                {
                    for (int r = 0; r < Size; r++)
                    {
                        var parts = dataLines[index++].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length >= 3)
                        {
                            float valR = float.Parse(parts[0], CultureInfo.InvariantCulture);
                            float valG = float.Parse(parts[1], CultureInfo.InvariantCulture);
                            float valB = float.Parse(parts[2], CultureInfo.InvariantCulture);
                            LutData[r, g, b] = new float[] { valR, valG, valB };
                        }
                    }
                }
            }
        }
    }
}
