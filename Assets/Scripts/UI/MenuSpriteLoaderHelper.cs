using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StickmanBeatEmUp.UI
{
    /// <summary>
    /// Helper chuyên trách chuẩn hóa đường dẫn và nạp Sprite từ đĩa/Resources tách ra từ UIManager theo SRP.
    /// Xử lý ngoại lệ I/O cụ thể, không nuốt lỗi trống.
    /// </summary>
    public static class MenuSpriteLoaderHelper
    {
        public static string NormalizePngFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return string.Empty;

            string trimmed = fileName.Trim().Replace('\\', '/');
            string[] prefixes =
            {
                "Assets/Sprites/UI/GlassHUD/",
                "Assets/Sprites/UI/Glassmorphism/",
                "Assets/Sprites/UI/Glass/",
                "Assets/Sprites/UI/Items/",
                "Assets/Sprites/UI/",
                "GlassHUD/",
                "Glassmorphism/",
                "Glass/"
            };

            for (int i = 0; i < prefixes.Length; i++)
            {
                if (trimmed.StartsWith(prefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    trimmed = trimmed.Substring(prefixes[i].Length);
                    break;
                }
            }

            if (!Path.HasExtension(trimmed))
            {
                trimmed += ".png";
            }

            return trimmed;
        }

        public static Sprite TryCreateSpriteFromDisk(
            string diskPath,
            Vector4 sliceBorder,
            List<UnityEngine.Object> runtimeAssetRegistry)
        {
            if (string.IsNullOrEmpty(diskPath) || !File.Exists(diskPath)) return null;

            try
            {
                byte[] bytes = File.ReadAllBytes(diskPath);
                if (bytes == null || bytes.Length == 0) return null;

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                if (!tex.LoadImage(bytes, false))
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                    return null;
                }

                tex.hideFlags = HideFlags.DontSave;
                Sprite created = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect,
                    sliceBorder);
                created.name = Path.GetFileNameWithoutExtension(diskPath);
                created.hideFlags = HideFlags.DontSave;

                if (runtimeAssetRegistry != null)
                {
                    runtimeAssetRegistry.Add(tex);
                    runtimeAssetRegistry.Add(created);
                }

                return created;
            }
            catch (IOException ex)
            {
                Debug.Log($"[MenuSpriteLoaderHelper][SPRITE_IO_ERROR] Failed reading '{diskPath}': {ex.Message}");
                return null;
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.Log($"[MenuSpriteLoaderHelper][SPRITE_PERM_ERROR] Access denied '{diskPath}': {ex.Message}");
                return null;
            }
            catch (ArgumentException ex)
            {
                Debug.Log($"[MenuSpriteLoaderHelper][SPRITE_ARG_ERROR] Invalid image '{diskPath}': {ex.Message}");
                return null;
            }
        }
    }
}
