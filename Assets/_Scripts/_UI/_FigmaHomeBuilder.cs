#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class _FigmaHomeBuilder
{
    private const string ScenePath = "Assets/Scenes/FreeAspectTest.unity";
    private const string Art = "Assets/_Assets/_FigmaHome/";
    private const string ContentName = "FigmaHome";
    private static readonly Color32 Blue = new(56, 67, 108, 255);
    private static readonly Color32 Grey = new(151, 151, 151, 255);
    private static readonly Color32 FooterGrey = new(217, 217, 217, 255);
    private static readonly Color32 PlayGreen = new(60, 164, 75, 255);

    [MenuItem("Tools/Neon Ascent/Build Figma Home UI")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play mode before building UI.");

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        if (scene.isDirty)
            throw new InvalidOperationException("Save your existing FreeAspectTest changes before rebuilding UI.");

        AssetDatabase.Refresh();
        var icons = new[] { "PrimaryCoinIcon", "SecondaryCoinIcon", "ShopIcon", "RecordsIcon", "FooterDivider", "SettingsIcon" }
            .ToDictionary(name => name, name => SpriteFrom(Art + name + ".png"));
        TMP_FontAsset font = GetFont();
        Sprite gradient = Gradient();
        Sprite pill = Panel("CounterPanel", 971, 122, 61);
        Sprite square = Panel("SquareButton", 314, 314, 100);
        Sprite wide = Panel("PlayButton", 444, 314, 100);
        Sprite pillShadow = Shadow("CounterShadow", 971, 122, 61, 12f);
        Sprite squareShadow = Shadow("SquareShadow", 314, 314, 100, 8.4f);
        Sprite wideShadow = Shadow("PlayShadow", 444, 314, 100, 8.4f);

        var canvas = scene.GetRootGameObjects()
            .Select(root => root.GetComponent<Canvas>()).FirstOrDefault(item => item != null);
        if (canvas == null)
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            canvas = canvasObject.GetComponent<Canvas>();
        }

        canvas.gameObject.layer = LayerMask.NameToLayer("UI");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.transform.localScale = Vector3.one;
        canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        var scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        if (!canvas.TryGetComponent<GraphicRaycaster>(out _)) canvas.gameObject.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = (RectTransform)canvas.transform;
        if (canvasRect.Find(ContentName) is Transform oldContent) UnityEngine.Object.DestroyImmediate(oldContent.gameObject);
        RectTransform root = Stretch(ContentName, canvasRect);
        root.SetAsFirstSibling();
        ImageFor(Stretch("Background", root), gradient, Color.white);
        RectTransform top = Section("Header", root, 1f, 327f);
        RectTransform bottom = Section("Footer", root, 0f, 493f);

        DropShadow(top, pillShadow, 65, 205, 971, 122, 8);
        ImageFor(Box("CurrencyBar", top, 65, 205, 971, 122), pill, Color.white);
        Label(top, "PrimaryCount", "9999", font, Color.white, 50, 271, 235, 192.03f, 68.61f, false);
        Label(top, "SecondaryCount", "9999", font, Color.white, 50, 654, 232, 192.03f, 68.61f, false);
        Icon(top, "PrimaryCoinIcon", icons["PrimaryCoinIcon"], 452, 230, 77, 75);
        Icon(top, "SecondaryCoinIcon", icons["SecondaryCoinIcon"], 564, 243, 74, 62);
        ImageFor(Box("CurrencyDivider", top, 540, 236, 20, 57), null, Grey);
        Image gear = Icon(top, "SettingsButton", icons["SettingsIcon"], 1061, 191, 150, 155);
        AddButton(gear);

        // Footer root starts at design y=2307 (1260x2800 frame).
        ImageFor(Box("FooterBackground", bottom, 0, 79, 1260, 414), null, FooterGrey);
        Icon(bottom, "FooterDivider", icons["FooterDivider"], -.32f, .5f, 1260.63f, 88.99f);
        RectTransform shop = BuildButton("ShopButton", bottom, square, squareShadow, 47, 132, 314, 314);
        RectTransform play = BuildButton("PlayButton", bottom, wide, wideShadow, 408, 132, 444, 314);
        RectTransform records = BuildButton("RecordsButton", bottom, square, squareShadow, 899, 132, 314, 314);
        Icon(shop, "ShopIcon", icons["ShopIcon"], 77, 80, 159, 163);
        Label(play, "PlayLabel", "PLAY", font, PlayGreen, 100, 55, 97, 335, 125, true);
        Icon(records, "RecordsIcon", icons["RecordsIcon"], 88, 73, 169, 169);

        root.gameObject.AddComponent<_FigmaHomeLayout>().SetSections(top, bottom);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save FreeAspectTest.");
        AssetDatabase.SaveAssets();
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("Figma Home UI built and saved in FreeAspectTest (209:1859).");
    }

    private static RectTransform Rect(string name, RectTransform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        return rect;
    }

    private static RectTransform Stretch(string name, RectTransform parent)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform Section(string name, RectTransform parent, float edge, float height)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, edge);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(_FigmaHomeLayout.DesignWidth, height);
        return rect;
    }

    private static RectTransform Box(string name, RectTransform parent, float x, float y, float w, float h)
    {
        var rect = Rect(name, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private static Image ImageFor(RectTransform rect, Sprite sprite, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Image Icon(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h)
        => ImageFor(Box(name, parent, x, y, w, h), sprite, Color.white);

    private static void AddButton(Image image)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(.95f, .95f, 1f);
        colors.pressedColor = new Color(.76f, .78f, .87f);
        button.colors = colors;
    }

    private static RectTransform BuildButton(string name, RectTransform parent, Sprite sprite, Sprite shadow,
        float x, float y, float w, float h)
    {
        DropShadow(parent, shadow, x, y, w, h, 7);
        var button = Box(name, parent, x, y, w, h);
        AddButton(ImageFor(button, sprite, Color.white));
        return button;
    }

    private static void DropShadow(RectTransform parent, Sprite shadow, float x, float y, float w, float h, float dy)
    {
        const int pad = 24;
        Icon(parent, "PanelShadow", shadow, x - pad, y - pad + dy, w + pad * 2, h + pad * 2);
    }

    private static void Label(RectTransform parent, string name, string value, TMP_FontAsset font, Color color,
        float size, float x, float y, float w, float h, bool centered)
    {
        Place(name + "Shadow", new Color(0, 0, 0, .25f), y + 9);
        Place(name, color, y);
        return;

        void Place(string objectName, Color tint, float top)
        {
            var text = Box(objectName, parent, x, top, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.characterSpacing = 5f;
            text.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            text.color = tint;
            text.raycastTarget = false;
        }
    }

    private static TMP_FontAsset GetFont()
    {
        const string fontPath = Art + "OrbitronSDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if (existing != null) return existing;
        var orbitron = AssetDatabase.LoadAssetAtPath<Font>(Art + "Orbitron.ttf");
        if (orbitron == null) return TMP_Settings.defaultFontAsset;
        var font = TMP_FontAsset.CreateFontAsset(orbitron);
        if (font == null) return TMP_Settings.defaultFontAsset;
        font.name = "OrbitronSDF";
        AssetDatabase.CreateAsset(font, fontPath);
        font.TryAddCharacters("PLAY0123456789");
        font.material.name = "Orbitron Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
        EditorUtility.SetDirty(font);
        return font;
    }

    private static Sprite Gradient() => Generate("HomeSkyGradient", 16, 256, (_, y) =>
        Color32.Lerp(new Color32(22, 19, 64, 255), new Color32(33, 45, 97, 255), y / 255f));

    private static Sprite Panel(string name, int width, int height, float r) => Generate(name, width, height, (x, y) =>
    {
        float d = Distance(x, y, width, height, r);
        Color32 color = Color32.Lerp(Grey, Blue, Mathf.Clamp01(-d - 11.5f));
        color.a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(.5f - d));
        return color;
    });

    private static Sprite Shadow(string name, int width, int height, float r, float blur) =>
        Generate(name, width + 48, height + 48, (x, y) =>
        {
            float d = Distance(x - 24, y - 24, width, height, r);
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, (d + blur) / (2f * blur));
            return new Color32(0, 0, 0, (byte)Mathf.RoundToInt(64f * alpha));
        });

    private static float Distance(int x, int y, int w, int h, float r)
    {
        var q = new Vector2(Mathf.Abs(x + .5f - w / 2f) - w / 2f + r,
            Mathf.Abs(y + .5f - h / 2f) - h / 2f + r);
        return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    private static Sprite Generate(string name, int width, int height, Func<int, int, Color32> pixel)
    {
        string path = Art + name + ".png";
        if (!File.Exists(path))
        {
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) pixels[y * width + x] = pixel(x, y);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
        return SpriteFrom(path);
    }

    private static Sprite SpriteFrom(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new IOException("Could not import Figma sprite: " + path);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
            importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new IOException("Could not load Figma sprite: " + path);
        return sprite;
    }
}
#endif
