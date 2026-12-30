using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Hidden.Core;
using Hidden.Game;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Hidden.Editor
{
    // Draws the level's, the shop's, the prison's and the jobs' atlases from shape tables and slices them, so no hand-made art or external tool is involved.
    public static class FigureArtBuilder
    {
        public const string TexturePath = PlaceholderArt.Directory + "/figures.png";
        public const string SetPath = PlaceholderArt.Directory + "/figures.asset";
        public const int AtlasWidth = 512;
        public const int AtlasHeight = 640;
        public const string ShopTexturePath = PlaceholderArt.Directory + "/figures_shop.png";
        public const string ShopSetPath = PlaceholderArt.Directory + "/figures_shop.asset";
        public const int ShopAtlasWidth = 2048;
        public const int ShopAtlasHeight = 2560;
        // Unity shrinks anything larger than a texture's limit, and the usual one is 2048.
        const int UsualMaxSize = 2048;
        // The shop's preview draws a figure about four times larger than the level does.
        public const int ShopPixelsPerUnit = 8;
        public const string PrisonTexturePath = PlaceholderArt.Directory + "/figures_prison.png";
        public const string PrisonSetPath = PlaceholderArt.Directory + "/figures_prison.asset";

        public const string JobTexturePath = PlaceholderArt.Directory + "/figures_jobs.png";
        public const string JobSetPath = PlaceholderArt.Directory + "/figures_jobs.asset";

        // The Ghorma is drawn in the level at about half of its sheet's size and in the shop at a little over the sharper one's.
        public const string GhormaTexturePath = PlaceholderArt.Directory + "/figures_ghorma.png";
        public const int GhormaAtlasSize = 512;
        public const int GhormaPixelsPerUnit = 4;
        public const string GhormaShopTexturePath = PlaceholderArt.Directory + "/figures_ghorma_shop.png";
        public const int GhormaShopAtlasSize = 1024;

        const int GapPixels = 2;
        const int BleedPasses = 2;

        public static void Create()
        {
            Directory.CreateDirectory(PlaceholderArt.Directory);
            var level = BuildAtlas(FigureShapes.All(), TexturePath, AtlasWidth, AtlasHeight, FigureRaster.PixelsPerUnit, TextureImporterCompression.Uncompressed);
            AddTo(level, BuildAtlas(PrisonerShapes.Playing(), GhormaTexturePath, GhormaAtlasSize, GhormaAtlasSize, GhormaPixelsPerUnit, TextureImporterCompression.Uncompressed));
            UpdateSet<FigureArtSet>(SetPath, set =>
            {
                Fill(set.prisoner, level);
                Fill(set.officer, "officer_", level);
                Fill(set, string.Empty, level);
            });

            var shop = BuildAtlas(PrisonerShapes.All().Concat(ShopShapes.All()).ToList(), ShopTexturePath, ShopAtlasWidth, ShopAtlasHeight, ShopPixelsPerUnit,
                TextureImporterCompression.CompressedHQ);
            AddTo(shop, BuildAtlas(PrisonerShapes.Playing(), GhormaShopTexturePath, GhormaShopAtlasSize, GhormaShopAtlasSize, ShopPixelsPerUnit, TextureImporterCompression.CompressedHQ));
            UpdateSet<ShopArtSet>(ShopSetPath, set =>
            {
                Fill(set.prisoner, shop);
                Fill(set, string.Empty, shop);
            });

            var prison = BuildAtlas(PrisonShapes.All(), PrisonTexturePath, PrisonShapes.AtlasWidth, PrisonShapes.AtlasHeight, PrisonShapes.PixelsPerUnit, TextureImporterCompression.CompressedHQ);
            UpdateSet<PrisonArtSet>(PrisonSetPath, set =>
            {
                set.inmates = PrisonShapes.Neighbours.Select(name =>
                {
                    var inmate = new InmateArt();
                    Fill(inmate, "inmate_" + name + "_", prison);
                    inmate.mouth = ToColor(PrisonShapes.MouthOf(name));
                    inmate.brow = ToColor(PrisonShapes.BrowOf(name));
                    inmate.whites = PrisonShapes.HasEyeWhites(name);
                    inmate.browUp = PrisonShapes.BrowUpOf(name);
                    return inmate;
                }).ToArray();
                Fill(set.officer, "officer_", prison);
                Fill(set.mood, "mood_", prison);
                set.scared = Catalogue.InSlot(ItemSlot.Skin).Select(tone =>
                {
                    var scared = new ScaredArt { id = tone.Id };
                    Fill(scared, "scared_" + tone.Id + "_", prison);
                    return scared;
                }).ToArray();
                Fill(set, string.Empty, prison);
            });

            var jobs = BuildAtlas(JobShapes.All(), JobTexturePath, JobShapes.AtlasSize, JobShapes.AtlasSize, JobShapes.PixelsPerUnit, TextureImporterCompression.CompressedHQ);
            UpdateSet<JobArtSet>(JobSetPath, set => Fill(set, string.Empty, jobs));
        }

        static Color ToColor(string hex)
        {
            Rgba c = Rgba.Hex(hex);
            return new Color32(c.R, c.G, c.B, c.A);
        }

        static void AddTo(Dictionary<string, Sprite> all, Dictionary<string, Sprite> more)
        {
            foreach (KeyValuePair<string, Sprite> sprite in more) all.Add(sprite.Key, sprite.Value);
        }

        static Dictionary<string, Sprite> BuildAtlas(IReadOnlyList<PartArt> parts, string path, int width, int height, int pixelsPerUnit, TextureImporterCompression compression)
        {
            var bounds = new (int X0, int Y0, int X1, int Y1)[parts.Count];
            var sizes = new (int Width, int Height)[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                FigureRaster.Bounds(parts[i].Shapes, out bounds[i].X0, out bounds[i].Y0, out bounds[i].X1, out bounds[i].Y1);
                sizes[i] = ((bounds[i].X1 - bounds[i].X0) * pixelsPerUnit, (bounds[i].Y1 - bounds[i].Y0) * pixelsPerUnit);
            }
            (int X, int Y)[] at = FigureRaster.Pack(sizes, width, height, GapPixels);

            var atlas = new Rgba[width * height];
            for (int i = 0; i < parts.Count; i++)
            {
                Rgba[] pixels = FigureRaster.Render(parts[i].Shapes, bounds[i].X0, bounds[i].Y0, bounds[i].X1, bounds[i].Y1, pixelsPerUnit);
                for (int y = 0; y < sizes[i].Height; y++)
                    for (int x = 0; x < sizes[i].Width; x++)
                        atlas[(at[i].Y + y) * width + at[i].X + x] = pixels[y * sizes[i].Width + x];
            }
            FigureRaster.Bleed(atlas, width, height, BleedPasses);

            WriteTexture(atlas, path, width, height);
            ImportAndSlice(path, width, height, pixelsPerUnit, compression, parts.Select(p => p.Name).ToArray(), bounds, sizes, at);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        }

        static void WriteTexture(Rgba[] atlas, string path, int width, int height)
        {
            // Unity's rows run bottom to top; the atlas is laid out top to bottom.
            var colors = new Color32[atlas.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Rgba c = atlas[y * width + x];
                    colors[(height - 1 - y) * width + x] = new Color32(c.R, c.G, c.B, c.A);
                }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                texture.SetPixels32(colors);
                png = texture.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            // An identical file is left alone so a second setup run does not touch the working tree.
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png)) File.WriteAllBytes(path, png);
        }

        static void ImportAndSlice(string path, int atlasWidth, int atlasHeight, int pixelsPerUnit, TextureImporterCompression compression, string[] names,
            (int X0, int Y0, int X1, int Y1)[] bounds, (int Width, int Height)[] sizes, (int X, int Y)[] at)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("No texture importer for " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = Mathf.Max(UsualMaxSize, Mathf.NextPowerOfTwo(Mathf.Max(atlasWidth, atlasHeight)));
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = compression;
            importer.SaveAndReimport();

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            var rects = new SpriteRect[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int width = sizes[i].Width;
                int height = sizes[i].Height;
                // Ids come from the name, so a rebuild keeps every reference to a sprite.
                rects[i] = new SpriteRect
                {
                    name = names[i],
                    spriteID = new GUID(Hash128.Compute(names[i]).ToString()),
                    rect = new Rect(at[i].X, atlasHeight - at[i].Y - height, width, height),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(-bounds[i].X0 / (float)(bounds[i].X1 - bounds[i].X0), bounds[i].Y1 / (float)(bounds[i].Y1 - bounds[i].Y0)),
                };
            }
            provider.SetSpriteRects(rects);
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToArray());
            provider.Apply();
            importer.SaveAndReimport();
        }

        static void UpdateSet<T>(string path, Action<T> fill) where T : ScriptableObject
        {
            var set = AssetDatabase.LoadAssetAtPath<T>(path);
            bool created = set == null;
            if (created) set = ScriptableObject.CreateInstance<T>();

            fill(set);

            if (created) AssetDatabase.CreateAsset(set, path);
            else EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
        }

        static void Fill(PrisonerArt prisoner, Dictionary<string, Sprite> sprites)
        {
            prisoner.tones = Catalogue.InSlot(ItemSlot.Skin).Select(item =>
            {
                var tone = new ToneArt { id = item.Id };
                Fill(tone, item.Id + "_", sprites);
                return tone;
            }).ToArray();
            prisoner.outfits = Catalogue.InSlot(ItemSlot.Outfit).Select(item =>
            {
                var outfit = new OutfitArt { id = item.Id, coversSkin = PrisonerShapes.CoversSkin(item.Id) };
                Fill(outfit, item.Id + "_", sprites);
                return outfit;
            }).ToArray();
            prisoner.wear = Catalogue.InSlot(ItemSlot.Cap).Concat(Catalogue.InSlot(ItemSlot.Extra)).Where(item => !item.Free)
                .Select(item => Wear(item, sprites)).ToArray();
            prisoner.hands = prisoner.tones.Select(t => t.id).Concat(prisoner.outfits.Where(o => o.coversSkin).Select(o => o.id)).Select(id =>
            {
                var hand = new HandArt { id = id };
                Fill(hand, id + "_", sprites);
                return hand;
            }).ToArray();
            Fill(prisoner.ghorma, "ghorma_", sprites);
        }

        // A view without a drawing of its own is a part that looks the same from everywhere, or one that is out of sight.
        static WearArt Wear(ItemDef item, Dictionary<string, Sprite> sprites)
        {
            sprites.TryGetValue(item.Id + "_any", out Sprite any);
            Sprite In(string view) => sprites.TryGetValue(item.Id + "_" + view, out Sprite sprite) ? sprite : any;
            var wear = new WearArt { id = item.Id, layer = LayerOf(item), side = In("side"), front = In("front"), back = In("back") };
            if (wear.side == null && wear.front == null && wear.back == null)
                throw new InvalidOperationException("The atlas has no sprite for '" + item.Id + "'.");
            return wear;
        }

        static WearLayer LayerOf(ItemDef item)
        {
            if (item.Slot == ItemSlot.Cap) return WearLayer.Crown;
            switch (item.Id)
            {
                case "extra_gold_chain": return WearLayer.Chest;
                case "extra_gold_bracelet": return WearLayer.RightWrist;
                case "extra_prayer_beads":
                case Catalogue.Ghorma: return WearLayer.LeftHand;
                case "extra_gold_earring": return WearLayer.LeftEar;
                case "extra_sunglasses": return WearLayer.Face;
                case "extra_scarf": return WearLayer.Scarf;
                case "extra_plaster": return WearLayer.Cheek;
                case "extra_watch": return WearLayer.LeftWrist;
                default: throw new InvalidOperationException("No layer is chosen for '" + item.Id + "'.");
            }
        }

        static void Fill(object target, string prefix, Dictionary<string, Sprite> sprites)
        {
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(Sprite)) continue;
                if (!sprites.TryGetValue(prefix + field.Name, out Sprite sprite))
                    throw new InvalidOperationException("The atlas has no sprite '" + prefix + field.Name + "'.");
                field.SetValue(target, sprite);
            }
        }
    }
}
