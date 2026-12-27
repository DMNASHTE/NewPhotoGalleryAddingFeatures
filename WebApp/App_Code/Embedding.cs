using System;
using System.Collections.Generic;

namespace SmartPhotoGallery
{
    public static class Embedding
    {
        public static byte[] ToBytes(IList<float> values)
        {
            if (values == null || values.Count != 128)
                throw new ArgumentException("Expected 128 embedding values.");
            byte[] bytes = new byte[values.Count * 4];
            Buffer.BlockCopy(ToArray(values), 0, bytes, 0, bytes.Length);
            return bytes;
        }

        private static float[] ToArray(IList<float> values)
        {
            float[] result = new float[values.Count];
            for (int i = 0; i < values.Count; i++) result[i] = values[i];
            return result;
        }

        public static float[] FromBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length != 512)
                throw new ArgumentException("Embedding blob must be 512 bytes.");
            float[] values = new float[128];
            Buffer.BlockCopy(bytes, 0, values, 0, 512);
            return values;
        }

        public static double Cosine(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != 128 || b.Length != 128)
                throw new ArgumentException("Invalid embedding dimensions.");
            double dot = 0, na = 0, nb = 0;
            for (int i = 0; i < 128; i++)
            {
                dot += a[i] * b[i];
                na += a[i] * a[i];
                nb += b[i] * b[i];
            }
            if (na == 0 || nb == 0) return 0;
            return dot / (Math.Sqrt(na) * Math.Sqrt(nb));
        }
    }
}
