using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class TextureChannelSwapper : EditorWindow
{
    // ── Channel enum ──────────────────────────────────────────────────────────
    private enum Channel { R, G, B, A }

    // ── State ─────────────────────────────────────────────────────────────────
    private List<Texture2D> textures  = new List<Texture2D>();
    private Channel         channelA  = Channel.R;
    private Channel         channelB  = Channel.B;
    private string          outputSuffix = "_swapped";
    private Vector2         scroll;
    private string          statusMessage = "";
    private MessageType     statusType    = MessageType.None;

    // ── Menu item ─────────────────────────────────────────────────────────────
    [MenuItem("Tools/Texture Channel Swapper")]
    public static void ShowWindow()
    {
        var win = GetWindow<TextureChannelSwapper>("Channel Swapper");
        win.minSize = new Vector2(380, 300);
    }

    // ── GUI ───────────────────────────────────────────────────────────────────
    private void OnGUI()
    {
        GUILayout.Label("Texture Channel Swapper", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        // Texture list
        GUILayout.Label("Textures", EditorStyles.miniBoldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.MaxHeight(200));
        for (int i = 0; i < textures.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            textures[i] = (Texture2D)EditorGUILayout.ObjectField(
                textures[i], typeof(Texture2D), false);
            if (GUILayout.Button("✕", GUILayout.Width(24)))
            { textures.RemoveAt(i); i--; }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Add Slot"))  textures.Add(null);
        if (GUILayout.Button("Clear All"))   { textures.Clear(); statusMessage = ""; }
        EditorGUILayout.EndHorizontal();

        // Drag-and-drop zone
        Rect dropRect = GUILayoutUtility.GetRect(0, 30, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "↓ Drag textures here", EditorStyles.helpBox);
        HandleDragDrop(dropRect);

        EditorGUILayout.Space(8);

        // Channel pickers
        GUILayout.Label("Channels to Swap", EditorStyles.miniBoldLabel);
        channelA = (Channel)EditorGUILayout.EnumPopup("Channel A", channelA);
        channelB = (Channel)EditorGUILayout.EnumPopup("Channel B", channelB);

        if (channelA == channelB)
            EditorGUILayout.HelpBox("Channel A and B are the same — nothing will change.", MessageType.Warning);

        EditorGUILayout.Space(4);
        outputSuffix = EditorGUILayout.TextField("Output Suffix", outputSuffix);
        EditorGUILayout.Space(8);

        bool ready = textures.Exists(t => t != null) && channelA != channelB;
        GUI.enabled = ready;
        if (GUILayout.Button("Swap Channels", GUILayout.Height(32)))
            ProcessTextures();
        GUI.enabled = true;

        if (!string.IsNullOrEmpty(statusMessage))
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox(statusMessage, statusType);
        }
    }

    // ── Drag-and-drop ─────────────────────────────────────────────────────────
    private void HandleDragDrop(Rect dropRect)
    {
        Event evt = Event.current;
        if (!dropRect.Contains(evt.mousePosition)) return;

        if (evt.type == EventType.DragUpdated)
        { DragAndDrop.visualMode = DragAndDropVisualMode.Copy; evt.Use(); }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            foreach (Object obj in DragAndDrop.objectReferences)
                if (obj is Texture2D tex && !textures.Contains(tex))
                    textures.Add(tex);
            evt.Use();
        }
    }

    // ── Core processing ───────────────────────────────────────────────────────
    private void ProcessTextures()
    {
        int success = 0, skipped = 0;

        foreach (Texture2D src in textures)
        {
            if (src == null) { skipped++; continue; }

            string srcPath = AssetDatabase.GetAssetPath(src);
            if (string.IsNullOrEmpty(srcPath)) { skipped++; continue; }

            // ── 1. Temporarily enable Read/Write so we can sample pixels ──────
            TextureImporter importer = AssetImporter.GetAtPath(srcPath) as TextureImporter;
            if (importer == null) { skipped++; continue; }

            bool wasReadable      = importer.isReadable;
            bool wasSRGB          = importer.sRGBTexture;
            TextureImporterCompression wasCompression = importer.textureCompression;

            // Force uncompressed + readable + linear so GetPixels returns raw values
            importer.isReadable         = true;
            importer.sRGBTexture        = false;   // KEY: read linear, no gamma mangling
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            // ── 2. Read pixels then convert sRGB → linear so values are correct ─
            Color[] pixels = src.GetPixels();
            if (wasSRGB)
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = pixels[i].linear;   // gamma-decode before operating

            // ── 3. Swap the two chosen channels ──────────────────────────────
            SwapChannels(pixels, channelA, channelB);

            // ── 4. Write — keep as linear, output importer will stay linear too
            Texture2D result = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            result.SetPixels(pixels);
            result.Apply();

            string dir     = Path.GetDirectoryName(srcPath);
            string name    = Path.GetFileNameWithoutExtension(srcPath);
            string outPath = Path.Combine(dir, name + outputSuffix + ".png").Replace('\\', '/');

            File.WriteAllBytes(outPath, result.EncodeToPNG());
            DestroyImmediate(result);

            // ── 5. Restore the original import settings on the SOURCE ─────────
            importer.isReadable         = wasReadable;
            importer.sRGBTexture        = wasSRGB;
            importer.textureCompression = wasCompression;
            importer.SaveAndReimport();

            // ── 6. Import the output and match sRGB setting to source ─────────
            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            TextureImporter outImporter = AssetImporter.GetAtPath(outPath) as TextureImporter;
            if (outImporter != null)
            {
                outImporter.sRGBTexture = false;   // data texture — always linear
                outImporter.SaveAndReimport();
            }

            success++;
        }

        AssetDatabase.Refresh();

        if (success > 0)
        {
            statusMessage = $"Done! {success} texture(s) saved with suffix '{outputSuffix}'." +
                            (skipped > 0 ? $" ({skipped} skipped)" : "");
            statusType = MessageType.Info;
        }
        else
        {
            statusMessage = "No textures were processed. Check that assets are valid.";
            statusType = MessageType.Error;
        }
    }

    // ── Channel swap on pixel array ───────────────────────────────────────────
    private static void SwapChannels(Color[] pixels, Channel a, Channel b)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            float va = GetChannel(pixels[i], a);
            float vb = GetChannel(pixels[i], b);
            pixels[i] = SetChannel(pixels[i], a, vb);
            pixels[i] = SetChannel(pixels[i], b, va);
        }
    }

    private static float GetChannel(Color c, Channel ch) => ch switch
    {
        Channel.R => c.r,
        Channel.G => c.g,
        Channel.B => c.b,
        Channel.A => c.a,
        _          => 0f
    };

    private static Color SetChannel(Color c, Channel ch, float v) => ch switch
    {
        Channel.R => new Color(v,   c.g, c.b, c.a),
        Channel.G => new Color(c.r, v,   c.b, c.a),
        Channel.B => new Color(c.r, c.g, v,   c.a),
        Channel.A => new Color(c.r, c.g, c.b, v),
        _          => c
    };
}