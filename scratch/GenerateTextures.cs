using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

public class TextureGenerator
{
    static float SampleNoise(float[,] noise, int gridSize, int x, int y, int size)
    {
        float u = ((float)x / size) * gridSize;
        float v = ((float)y / size) * gridSize;
        int x0 = ((int)Math.Floor(u)) % gridSize;
        int y0 = ((int)Math.Floor(v)) % gridSize;
        int x1 = (x0 + 1) % gridSize;
        int y1 = (y0 + 1) % gridSize;
        float fx = u - (float)Math.Floor(u);
        float fy = v - (float)Math.Floor(v);
        float sx = fx * fx * (3f - 2f * fx);
        float sy = fy * fy * (3f - 2f * fy);

        float top = (1f - sx) * noise[x0, y0] + sx * noise[x1, y0];
        float bot = (1f - sx) * noise[x0, y1] + sx * noise[x1, y1];
        return (1f - sy) * top + sy * bot;
    }

    public static void GenerateAlcantara(string diffPath, string normPath, int size = 1024)
    {
        Console.WriteLine(string.Format("Generating Alcantara textures ({0}x{1})...", size, size));
        Random rand = new Random(1337);

        int g1 = 16, g2 = 64, g3 = 256;
        float[,] n1 = new float[g1, g1];
        float[,] n2 = new float[g2, g2];
        float[,] n3 = new float[g3, g3];

        for (int y = 0; y < g1; y++) for (int x = 0; x < g1; x++) n1[x, y] = (float)rand.NextDouble();
        for (int y = 0; y < g2; y++) for (int x = 0; x < g2; x++) n2[x, y] = (float)rand.NextDouble();
        for (int y = 0; y < g3; y++) for (int x = 0; x < g3; x++) n3[x, y] = (float)rand.NextDouble();

        float[,] heights = new float[size, size];
        byte[] diffPixels = new byte[size * size * 4];
        byte[] normPixels = new byte[size * size * 4];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float oct1 = SampleNoise(n1, g1, x, y, size);
                float oct2 = SampleNoise(n2, g2, x, y, size);
                float oct3 = SampleNoise(n3, g3, x, y, size);

                float micro = ((float)rand.NextDouble() - 0.5f) * 0.12f;
                float h = (oct1 * 0.52f + oct2 * 0.30f + oct3 * 0.18f) + micro;
                heights[x, y] = h;

                // Luxury Alcantara tone: soft suede micro-texture around 0.82 luminance
                float val = 0.80f + (h - 0.5f) * 0.26f;
                val = Math.Max(0f, Math.Min(1f, val));
                byte cByte = (byte)(val * 255f);

                int idx = (y * size + x) * 4;
                diffPixels[idx + 0] = (byte)Math.Max(0, cByte - 2); // B
                diffPixels[idx + 1] = cByte;                       // G
                diffPixels[idx + 2] = (byte)Math.Min(255, cByte + 2); // R
                diffPixels[idx + 3] = 255;                         // A
            }
        }

        // Tangent Normal
        float bumpStrength = 2.4f;
        for (int y = 0; y < size; y++)
        {
            int yp1 = (y + 1) % size;
            int ym1 = (y - 1 + size) % size;
            for (int x = 0; x < size; x++)
            {
                int xp1 = (x + 1) % size;
                int xm1 = (x - 1 + size) % size;

                float dx = (heights[xp1, y] - heights[xm1, y]) * bumpStrength;
                float dy = (heights[x, yp1] - heights[x, ym1]) * bumpStrength;
                float dz = 1.0f;

                float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                float nx = (-dx / len) * 0.5f + 0.5f;
                float ny = (-dy / len) * 0.5f + 0.5f;
                float nz = (dz / len) * 0.5f + 0.5f;

                int idx = (y * size + x) * 4;
                normPixels[idx + 0] = (byte)(Math.Max(0f, Math.Min(1f, nz)) * 255f); // B
                normPixels[idx + 1] = (byte)(Math.Max(0f, Math.Min(1f, ny)) * 255f); // G
                normPixels[idx + 2] = (byte)(Math.Max(0f, Math.Min(1f, nx)) * 255f); // R
                normPixels[idx + 3] = 255;                                           // A
            }
        }

        SaveBitmap(diffPixels, size, size, diffPath);
        SaveBitmap(normPixels, size, size, normPath);
        Console.WriteLine("Saved: " + diffPath + " and " + normPath);
    }

    public static void GenerateBrushedMetal(string diffPath, string normPath, int size = 1024)
    {
        Console.WriteLine(string.Format("Generating Brushed Metal textures ({0}x{1})...", size, size));
        Random rand = new Random(4242);

        float[] lineStrengths = new float[size];
        for (int y = 0; y < size; y++) lineStrengths[y] = ((float)rand.NextDouble() - 0.5f);

        float[] stripes = new float[size];
        for (int y = 0; y < size; y++)
        {
            float s = lineStrengths[y] * 0.55f;
            int ym1 = (y - 1 + size) % size;
            int yp1 = (y + 1) % size;
            s += (lineStrengths[ym1] + lineStrengths[yp1]) * 0.22f;
            stripes[y] = s;
        }

        float[,] heights = new float[size, size];
        byte[] diffPixels = new byte[size * size * 4];
        byte[] normPixels = new byte[size * size * 4];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float freqX = (float)Math.Sin(x * 2.0 * Math.PI / size * 4.0) * 0.04f +
                              (float)Math.Cos(x * 2.0 * Math.PI / size * 8.0) * 0.02f;
                float micro = ((float)rand.NextDouble() - 0.5f) * 0.06f;

                float h = 0.5f + (stripes[y] * 0.42f) + freqX + micro;
                heights[x, y] = h;

                // High-grade machined satin aluminium base: ~0.90 luminance with fine linear striations
                float val = 0.88f + (h - 0.5f) * 0.22f;
                val = Math.Max(0f, Math.Min(1f, val));
                byte cByte = (byte)(val * 255f);

                int idx = (y * size + x) * 4;
                diffPixels[idx + 0] = (byte)Math.Min(255, cByte + 2); // B (cool tone)
                diffPixels[idx + 1] = cByte;                          // G
                diffPixels[idx + 2] = (byte)Math.Max(0, cByte - 1);   // R
                diffPixels[idx + 3] = 255;                            // A
            }
        }

        // Tangent Normal Map (Anisotropic horizontal brushed lines: heavy dy slope, subtle dx)
        float bumpStrengthY = 4.8f;
        float bumpStrengthX = 0.4f;

        for (int y = 0; y < size; y++)
        {
            int yp1 = (y + 1) % size;
            int ym1 = (y - 1 + size) % size;
            for (int x = 0; x < size; x++)
            {
                int xp1 = (x + 1) % size;
                int xm1 = (x - 1 + size) % size;

                float dx = (heights[xp1, y] - heights[xm1, y]) * bumpStrengthX;
                float dy = (heights[x, yp1] - heights[x, ym1]) * bumpStrengthY;
                float dz = 1.0f;

                float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                float nx = (-dx / len) * 0.5f + 0.5f;
                float ny = (-dy / len) * 0.5f + 0.5f;
                float nz = (dz / len) * 0.5f + 0.5f;

                int idx = (y * size + x) * 4;
                normPixels[idx + 0] = (byte)(Math.Max(0f, Math.Min(1f, nz)) * 255f); // B
                normPixels[idx + 1] = (byte)(Math.Max(0f, Math.Min(1f, ny)) * 255f); // G
                normPixels[idx + 2] = (byte)(Math.Max(0f, Math.Min(1f, nx)) * 255f); // R
                normPixels[idx + 3] = 255;                                           // A
            }
        }

        SaveBitmap(diffPixels, size, size, diffPath);
        SaveBitmap(normPixels, size, size, normPath);
        Console.WriteLine("Saved: " + diffPath + " and " + normPath);
    }

    static void SaveBitmap(byte[] pixels, int width, int height, string path)
    {
        using (Bitmap bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            System.Runtime.InteropServices.Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bmp.UnlockBits(data);

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void Main()
    {
        GenerateAlcantara("Assets/Resources/CarTextures/alcantara_diffuse.png", "Assets/Resources/CarTextures/alcantara_normal.png", 1024);
        GenerateBrushedMetal("Assets/Resources/CarTextures/brushed_metal_diffuse.png", "Assets/Resources/CarTextures/brushed_metal_normal.png", 1024);
        Console.WriteLine("All textures successfully generated!");
    }
}
