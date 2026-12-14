using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PrismFoundry.Editor
{
    internal static class FoundryArt
    {
        internal const string Generated = "Assets/PrismFoundry/Generated";

        public static Material Material(string name, string shader, Color color, float polish = .5f, float glow = 0f)
        {
            string path = $"{Generated}/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;

            var material = new Material(Shader.Find(shader)) { name = name };
            if (material.HasProperty("_Color"))
            {
                material.color = color;
                material.SetFloat("_Polish", polish);
                material.SetFloat("_Glow", glow);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static Sprite Panel(bool inset)
        {
            string path = $"{Generated}/{(inset ? "Inlaid Button" : "Rounded Panel")}.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing)
                return existing;

            const int size = 96;
            const int corner = 17;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 cornerPoint = Vector2.Max(new Vector2(Mathf.Abs(x + .5f - size / 2f), Mathf.Abs(y + .5f - size / 2f)) - Vector2.one * (size / 2f - corner - 1), Vector2.zero);
                    float distance = cornerPoint.magnitude - corner;
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distance + 4f) * .24f));
                    float brightness = Mathf.Lerp(inset ? .78f : .82f, inset ? 1f : .93f, y / (size - 1f));
                    brightness *= Mathf.Lerp(1f, y > size / 2 ? 1.2f : .62f, edge);
                    byte shade = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(brightness));
                    byte alpha = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(.5f - distance));
                    pixels[y * size + x] = new Color32(shade, shade, shade, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(22, 22, 22, 22);
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite Medal(int type)
        {
            string path = $"{Generated}/Medal{type}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing) return existing;
            const int size = 160;
            var pixels = new Color32[size * size];
            Color tint = type == 0 ? new Color32(40,205,255,255) : type == 1 ?
                new Color32(202,108,255,255) : new Color32(255,174,44,255);
            float Stroke(Vector2 p, float x1, float y1, float x2, float y2)
            {
                Vector2 v = new Vector2(x2-x1,y2-y1);
                p -= new Vector2(x1,y1);
                return (p - v * Mathf.Clamp01(Vector2.Dot(p,v)/v.sqrMagnitude)).magnitude;
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x+.5f,y+.5f)/80f-Vector2.one;
                float r = p.magnitude;
                float theta = Mathf.Atan2(p.x,p.y);
                float alpha = Mathf.Clamp01((.95f-r)*80f);
                Color c = Color.Lerp(new Color(.04f,.06f,.2f),tint,.25f+.33f*(p.y+1f)*.5f);
                if (r>.8f) c = r>.89f ? tint*.68f : Color.Lerp(tint,Color.white,.2f+.38f*p.y);
                if (r>.95f) { c=tint; alpha=.33f*Mathf.Clamp01((1f-r)*20f); }
                float d;
                p.x=Mathf.Abs(p.x);
                if(type==0)
                {
                    float a = Mathf.Repeat(theta + Mathf.PI/6,Mathf.PI/3)-Mathf.PI/6;
                    p = new Vector2(Mathf.Abs(Mathf.Sin(a))*r, Mathf.Cos(a)*r);
                    d = Mathf.Min(Stroke(p,0,0,0,.57f), Stroke(p,0,.29f,.16f,.43f));
                }
                else if(type==1)
                {
                    p.y=Mathf.Abs(p.y);
                    d=Mathf.Min(Mathf.Abs(r-.39f), r-.095f);
                    d=Mathf.Min(d,Stroke(new Vector2(Mathf.Min(p.x,p.y),Mathf.Max(p.x,p.y)),0,.29f,0,.59f));
                }
                else if(type==2)
                {
                    d = Mathf.Min(Stroke(p,0,.56f,.46f,.38f),Stroke(p,.46f,.38f,.38f,-.24f));
                    d = Mathf.Min(d,Stroke(p,.38f,-.24f,0,-.57f));
                    d = Mathf.Min(d,Stroke(p,0,.23f,0,-.21f));
                }
                else
                {
                    float a=Mathf.Repeat(theta+Mathf.PI/5,Mathf.PI*.4f)-Mathf.PI/5;
                    c=Color.Lerp(new Color(1,.55f,.17f),Color.white,Mathf.Clamp01(p.y+.63f));
                    if(r*(Mathf.Cos(a)+1.34f*Mathf.Abs(Mathf.Sin(a)))>.81f)
                        c=p.y>0?new Color(1f,1f,1f):new Color(.91f,.46f,.18f);
                    alpha=Mathf.Clamp01((.94f-r*(Mathf.Cos(a)+1.34f*Mathf.Abs(Mathf.Sin(a))))*80f);
                    d=1f;
                }
                c = Color.Lerp(c,Color.white,Mathf.Clamp01((.065f-d)*80f));
                c.a=alpha;
                pixels[y*size+x]=c;
            }
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;
            importer.maxTextureSize=type == 3 ? 64 : 128;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static AudioClip Sound(string name, float seconds, Func<float, float, float> wave)
        {
            string path = $"{Generated}/{name}.wav";
            AudioClip existing = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (existing)
                return existing;

            const int rate = 32000;
            int count = Mathf.CeilToInt(seconds * rate);
            var noise = new System.Random(9123);
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(0x46464952u);
                writer.Write(36 + count * 2);
                writer.Write(0x45564157u);
                writer.Write(0x20746d66u);
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(0x61746164u);
                writer.Write(count * 2);
                for (int i = 0; i < count; i++)
                {
                    float time = (float)i / rate;
                    float envelope = Mathf.Clamp01(time * 420f) * Mathf.Clamp01((seconds - time) * 36f);
                    float raw = wave(time, (float)(noise.NextDouble() * 2 - 1));
                    writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(raw * envelope, -1f, 1f) * 32767f));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        public static float Sine(float cycles) => Mathf.Sin(cycles * 2f * Mathf.PI);
    }
}
