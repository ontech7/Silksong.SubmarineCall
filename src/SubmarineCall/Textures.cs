using System.IO;
using UnityEngine;

namespace SubmarineCall
{
    internal static class Textures
    {
        private static readonly System.Reflection.MethodInfo LoadImage =
            typeof(ImageConversion).GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });

        public static Texture2D ReadableCopy(Texture source)
        {
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                copy.Apply();
                return copy;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        public static Texture2D LoadPng(byte[] data)
        {
            if (data == null) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool loaded = LoadImage != null && (bool)LoadImage.Invoke(null, new object[] { texture, data, false });
            if (loaded) return texture;

            Object.Destroy(texture);
            return null;
        }

        public static void SavePng(Color32[] pixels, int width, int height, string path)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.Destroy(texture);
        }
    }
}
