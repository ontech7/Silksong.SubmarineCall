using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubmarineCall
{
    internal class SubmarineChildrenSkin : MonoBehaviour
    {
        private const string CollectionName = "Bone Beast Child Call Cln";
        private const string FramePrefix = "bone_beast_child_call0";
        private const string SheetFileName = "submarine_children_sheet.png";
        private const string EmbeddedSheet = "SubmarineCall." + SheetFileName;
        private const float SearchInterval = 0.5f;

        private tk2dSpriteCollectionData _collection;
        private Texture _atlas;
        private FrameLayout _layout;
        private Texture2D _skin;
        private bool _skinApplied;
        private float _nextSearch;

        private void Awake() => SceneManager.activeSceneChanged += OnSceneChanged;

        private void OnDestroy() => SceneManager.activeSceneChanged -= OnSceneChanged;

        private void OnSceneChanged(Scene previous, Scene next) => _nextSearch = 0f;

        private void Update()
        {
            if (_collection == null && !TryAttach()) return;

            bool wanted = _skin != null && Plugin.Enabled.Value && Islands.IsOnIsland();
            if (wanted != _skinApplied) SetSkin(wanted);
        }

        private bool TryAttach()
        {
            if (Time.unscaledTime < _nextSearch) return false;
            _nextSearch = Time.unscaledTime + SearchInterval;

            var collection = Resources.FindObjectsOfTypeAll<tk2dSpriteCollectionData>()
                .FirstOrDefault(c => c != null && c.spriteCollectionName == CollectionName);
            var atlas = FramesAtlas(collection);
            if (atlas == null) return false;

            _collection = collection;
            _atlas = atlas;
            _skinApplied = false;

            if (_layout == null && !Initialize())
            {
                enabled = false;
                return false;
            }
            if (_skin == null) enabled = false;
            return true;
        }

        private static Texture FramesAtlas(tk2dSpriteCollectionData collection)
        {
            var frame = collection?.spriteDefinitions?
                .FirstOrDefault(d => d != null && d.name != null && d.name.StartsWith(FramePrefix));
            return frame?.material != null ? frame.material.mainTexture : null;
        }

        private bool Initialize()
        {
            try
            {
                _layout = FrameLayout.Build(_collection, _atlas, FramePrefix);
                if (_layout == null)
                {
                    Plugin.Log.LogWarning("Beastling frames not found, keeping the original sprites");
                    return false;
                }

                if (Plugin.ExportTemplate.Value) ExportTemplate(_atlas);
                _skin = BuildSkin(_atlas);
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Could not prepare the submarine sprites: {e}");
                return false;
            }
        }

        private void SetSkin(bool useSkin)
        {
            var from = useSkin ? _atlas : _skin;
            var to = useSkin ? _skin : _atlas;
            foreach (var material in CollectionMaterials())
                if (material.mainTexture == from) material.mainTexture = to;
            _skinApplied = useSkin;
        }

        private IEnumerable<Material> CollectionMaterials()
        {
            var materials = new HashSet<Material>();
            materials.UnionWith(_collection.materials ?? Array.Empty<Material>());
            materials.UnionWith(_collection.materialInsts ?? Array.Empty<Material>());
            foreach (var definition in _collection.spriteDefinitions ?? Array.Empty<tk2dSpriteDefinition>())
            {
                if (definition == null) continue;
                materials.Add(definition.material);
                materials.Add(definition.materialInst);
            }
            return materials.Where(m => m != null);
        }

        private Texture2D BuildSkin(Texture atlas)
        {
            var sheet = Textures.LoadPng(ReadSheet(out string source));
            if (sheet == null)
            {
                Plugin.Log.LogError($"Could not read the sprite sheet from {source}, the islands keep the original beastlings");
                return null;
            }
            if (source != EmbeddedSheet) Plugin.Log.LogInfo($"Using custom sprite sheet {source}");

            var copy = Textures.ReadableCopy(atlas);
            try
            {
                var pixels = copy.GetPixels32();
                for (int i = 0; i < _layout.Frames.Count; i++)
                    PaintFrame(pixels, copy.width, copy.height, sheet, i);

                var skin = new Texture2D(copy.width, copy.height, TextureFormat.RGBA32, false)
                {
                    name = "SubmarineChildren",
                    filterMode = atlas.filterMode,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = atlas.anisoLevel,
                };
                skin.SetPixels32(pixels);
                skin.Apply(false, true);
                return skin;
            }
            finally
            {
                Destroy(copy);
                Destroy(sheet);
            }
        }

        private static byte[] ReadSheet(out string source)
        {
            source = Path.Combine(Plugin.PluginDir, SheetFileName);
            if (File.Exists(source)) return File.ReadAllBytes(source);

            source = EmbeddedSheet;
            using var stream = typeof(SubmarineChildrenSkin).Assembly.GetManifestResourceStream(EmbeddedSheet);
            if (stream == null) return null;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }

        private void PaintFrame(Color32[] pixels, int width, int height, Texture2D sheet, int index)
        {
            var frame = _layout.Frames[index];
            var cellOrigin = (Vector2)_layout.CellOrigin(index);
            var area = frame.TexelBounds(width, height);

            for (int y = area.yMin; y < area.yMax; y++)
            for (int x = area.xMin; x < area.xMax; x++)
            {
                var uv = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);
                if (!frame.TryUvToLocal(uv, out var local)) continue;

                var cell = cellOrigin + _layout.LocalToCell(local);
                pixels[y * width + x] = sheet.GetPixelBilinear(cell.x / _layout.SheetWidth, cell.y / _layout.SheetHeight);
            }
        }

        private void ExportTemplate(Texture atlas)
        {
            string dir = Path.Combine(Plugin.DataDir, "template");
            Directory.CreateDirectory(dir);

            var copy = Textures.ReadableCopy(atlas);
            var source = copy.GetPixels32();
            int width = _layout.SheetWidth, height = _layout.SheetHeight;
            var sheet = new Color32[width * height];
            var guide = new Color32[width * height];
            var magenta = new Color32(255, 0, 255, 255);
            var cyan = new Color32(0, 255, 255, 255);
            var index = new StringBuilder();

            for (int i = 0; i < _layout.Frames.Count; i++)
            {
                var frame = _layout.Frames[i];
                var origin = _layout.CellOrigin(i);
                var box = FrameBoxInCell(frame);

                for (int y = 0; y < _layout.CellHeight; y++)
                for (int x = 0; x < _layout.CellWidth; x++)
                {
                    int target = (origin.y + y) * width + origin.x + x;
                    var local = _layout.CellToLocal(new Vector2(x + 0.5f, y + 0.5f));
                    var color = frame.Contains(local) ? Sample(source, copy.width, copy.height, frame.LocalToUv(local)) : default;

                    sheet[target] = color;
                    bool cellBorder = x == 0 || y == 0 || x == _layout.CellWidth - 1 || y == _layout.CellHeight - 1;
                    bool boxBorder = (x == box.xMin || x == box.xMax) && y >= box.yMin && y <= box.yMax
                                  || (y == box.yMin || y == box.yMax) && x >= box.xMin && x <= box.xMax;
                    guide[target] = cellBorder ? magenta : boxBorder ? cyan : color;
                }
                index.AppendLine($"{i:00} {frame.Name}");
            }

            Textures.SavePng(sheet, width, height, Path.Combine(dir, "template_sheet.png"));
            Textures.SavePng(guide, width, height, Path.Combine(dir, "template_guide.png"));
            File.WriteAllText(Path.Combine(dir, "frames.txt"), index.ToString());
            Destroy(copy);
            Plugin.Log.LogInfo($"Template exported to {dir} ({width}x{height})");
        }

        private RectInt FrameBoxInCell(FrameLayout.Frame frame)
        {
            var min = _layout.LocalToCell(frame.Min);
            var max = _layout.LocalToCell(frame.Max);
            int xMin = Mathf.Clamp(Mathf.FloorToInt(min.x), 0, _layout.CellWidth - 1);
            int yMin = Mathf.Clamp(Mathf.FloorToInt(min.y), 0, _layout.CellHeight - 1);
            int xMax = Mathf.Clamp(Mathf.CeilToInt(max.x), 0, _layout.CellWidth - 1);
            int yMax = Mathf.Clamp(Mathf.CeilToInt(max.y), 0, _layout.CellHeight - 1);
            return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        private static Color32 Sample(Color32[] pixels, int width, int height, Vector2 uv)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * width), 0, width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(uv.y * height), 0, height - 1);
            return pixels[y * width + x];
        }
    }
}
