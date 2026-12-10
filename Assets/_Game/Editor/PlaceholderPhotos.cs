using System.IO;
using UnityEditor;
using UnityEngine;

namespace TwoGirls.EditorTools
{
    /// <summary>
    /// Dibuja fotos provisorias con figuras simples y las guarda como PNG en Data/Ejemplos/Fotos.
    /// Son solo para probar: después se reemplazan por fotos de verdad arrastrándolas al campo "Image"
    /// de cada entrada de la computadora.
    /// </summary>
    public static class PlaceholderPhotos
    {
        const int W = 320;
        const int H = 400;

        /// <summary>Selfie en el espejo del baño con la mano DERECHA (de la foto) vendada.</summary>
        public static Texture2D Selfie(string dataFolder) => Make(dataFolder, "Foto_Selfie", W, H, tex =>
        {
            // Azulejos
            Fill(tex, 0, 0, W, H, new Color(0.62f, 0.7f, 0.72f));
            for (int x = 0; x < W; x += 40) Fill(tex, x, 0, 2, H, new Color(0.5f, 0.58f, 0.6f));
            for (int y = 0; y < H; y += 40) Fill(tex, 0, y, W, 2, new Color(0.5f, 0.58f, 0.6f));

            var skin = new Color(0.86f, 0.68f, 0.56f);
            var shirt = new Color(0.25f, 0.35f, 0.55f);
            var hair = new Color(0.22f, 0.14f, 0.1f);

            // Cuerpo, pelo y cara
            Fill(tex, 90, 0, 140, 150, shirt);
            Circle(tex, 160, 225, 62, hair);
            Fill(tex, 98, 150, 124, 70, hair);
            Circle(tex, 160, 215, 48, skin);
            Circle(tex, 143, 225, 5, Color.black);
            Circle(tex, 177, 225, 5, Color.black);
            Fill(tex, 148, 192, 24, 4, new Color(0.6f, 0.3f, 0.3f));

            // Brazo izquierdo de la foto sosteniendo el celular
            Fill(tex, 40, 100, 50, 30, shirt);
            Fill(tex, 40, 130, 26, 110, skin);
            Fill(tex, 30, 240, 46, 80, new Color(0.1f, 0.1f, 0.12f));

            // Brazo derecho de la foto con la mano vendada, mostrando la palma
            Fill(tex, 230, 100, 50, 30, shirt);
            Fill(tex, 254, 130, 26, 110, skin);
            Circle(tex, 267, 262, 30, skin);
            Fill(tex, 240, 245, 54, 30, Color.white);
            Fill(tex, 240, 258, 54, 3, new Color(0.85f, 0.85f, 0.85f));
        });

        /// <summary>La playa de Mar del Plata, tres personas sonriendo.</summary>
        public static Texture2D Beach(string dataFolder) => Make(dataFolder, "Foto_MarDelPlata", 480, 320, tex =>
        {
            int w = tex.width, h = tex.height;
            for (int y = 0; y < h; y++)
                Fill(tex, 0, y, w, 1, Color.Lerp(new Color(0.55f, 0.75f, 0.95f), new Color(0.3f, 0.5f, 0.85f), (float)y / h));
            Circle(tex, 400, 260, 28, new Color(1f, 0.9f, 0.4f));
            Fill(tex, 0, 120, w, 60, new Color(0.15f, 0.4f, 0.6f));
            Fill(tex, 0, 175, w, 5, new Color(0.9f, 0.95f, 1f));
            Fill(tex, 0, 0, w, 120, new Color(0.9f, 0.82f, 0.6f));

            Person(tex, 150, new Color(0.8f, 0.3f, 0.3f));
            Person(tex, 240, new Color(0.3f, 0.5f, 0.8f));
            Person(tex, 330, new Color(0.3f, 0.7f, 0.4f));
        });

        static void Person(Texture2D tex, int x, Color shirt)
        {
            var skin = new Color(0.86f, 0.68f, 0.56f);
            Fill(tex, x - 8, 20, 6, 50, skin);
            Fill(tex, x + 2, 20, 6, 50, skin);
            Fill(tex, x - 18, 70, 36, 60, shirt);
            Fill(tex, x - 30, 115, 12, 40, skin);
            Fill(tex, x + 18, 115, 12, 40, skin);
            Circle(tex, x, 152, 20, skin);
            Circle(tex, x - 7, 157, 3, Color.black);
            Circle(tex, x + 7, 157, 3, Color.black);
            // Sonrisa
            for (int i = -8; i <= 8; i++)
            {
                int y = 145 - (int)Mathf.Round(Mathf.Sqrt(Mathf.Max(0f, 64f - i * i)) * 0.5f);
                Fill(tex, x + i, y, 1, 2, Color.black);
            }
        }

        // ───────────── Ayudas ─────────────

        delegate void Painter(Texture2D tex);

        static Texture2D Make(string dataFolder, string name, int width, int height, Painter paint)
        {
            string folder = dataFolder + "/Fotos";
            string path = folder + "/" + name + ".png";

            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(dataFolder, "Fotos");

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            paint(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            // Que Unity no la estire a potencia de 2 (si no, la foto se deforma).
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Fill(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            int x0 = Mathf.Max(0, x), y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(tex.width, x + w), y1 = Mathf.Min(tex.height, y + h);
            for (int py = y0; py < y1; py++)
                for (int px = x0; px < x1; px++)
                    tex.SetPixel(px, py, c);
        }

        static void Circle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            for (int py = cy - r; py <= cy + r; py++)
                for (int px = cx - r; px <= cx + r; px++)
                    if ((px - cx) * (px - cx) + (py - cy) * (py - cy) <= r * r &&
                        px >= 0 && py >= 0 && px < tex.width && py < tex.height)
                        tex.SetPixel(px, py, c);
        }
    }
}
