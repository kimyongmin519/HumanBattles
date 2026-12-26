using System;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace CoreSystem.Editor.SpriteAlignment
{
    public static class SpriteAlignmentUtility
    {
        public class SpriteInfo
        {
            public string path;
            public Texture2D texture;
            public TextureImporter importer;
            public SpriteRect sprite;
            public Vector2 sourceSize;
            public string error;
            public bool IsSupported => string.IsNullOrEmpty(error);
        }

        private static ISpriteEditorDataProvider GetProvider(TextureImporter importer)
        {
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            return provider;
        }

        public static SpriteInfo Load(string guid)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var info = new SpriteInfo { path = path, texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path), importer = AssetImporter.GetAtPath(path) as TextureImporter };
            if (info.importer == null || info.importer.textureType != TextureImporterType.Sprite)
            {
                info.error = "Sprite 타입의 이미지를 선택하세요.";
                return info;
            }

            info.importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            info.sourceSize = new Vector2(width, height);
            SpriteRect[] sprites = GetProvider(info.importer).GetSpriteRects();
            if (sprites.Length != 1)
            {
                info.error = $"스프라이트가 {sprites.Length}개인 이미지입니다. PPU가 공통이므로 이 도구는 이미지당 스프라이트 1개만 지원합니다.";
                return info;
            }

            info.sprite = sprites[0];
            return info;
        }

        public static bool IsCalibrated(SpriteAlignmentSettingsSO.Entry entry, SpriteInfo info)
        {
            return entry != null && info != null && info.IsSupported && entry.hasWaist && Contains(info.sprite.rect, entry.waist);
        }

        private static bool Contains(Rect rect, Vector2 point) => point.x >= rect.xMin && point.x <= rect.xMax && point.y >= rect.yMin && point.y <= rect.yMax;

        public static float GetPixelsPerUnit(float referencePixelsPerUnit, float uniformScale) => referencePixelsPerUnit / uniformScale;

        public static Vector2 GetPivot(Rect rect, Vector2 waist, float uniformScale, Vector2 offset)
            => (waist - offset / uniformScale - rect.position) / rect.size;

        public static Rect GetOverlayRect(Rect rect, Vector2 waist, float uniformScale, Vector2 offset)
            => new Rect((rect.x - waist.x) * uniformScale + offset.x, (waist.y - rect.yMax) * uniformScale - offset.y,
                rect.width * uniformScale, rect.height * uniformScale);

        public static Vector2 SourceToPreview(Vector2 point, Vector2 waist, float uniformScale, Vector2 offset)
        {
            Vector2 position = (point - waist) * uniformScale + offset;
            return new Vector2(position.x, -position.y);
        }

        public static Vector2 PreviewToSource(Vector2 point, Vector2 waist, float uniformScale, Vector2 offset)
            => (new Vector2(point.x, -point.y) - offset) / uniformScale + waist;

        public static bool CanApply(SpriteAlignmentSettingsSO.Entry entry, SpriteInfo info, bool isReference)
        {
            if (!IsCalibrated(entry, info)) return false;
            float scale = isReference ? 1f : entry.uniformScale;
            Vector2 offset = isReference ? Vector2.zero : entry.offset;
            if (!float.IsFinite(scale) || scale <= 0f || !float.IsFinite(offset.x) || !float.IsFinite(offset.y)) return false;
            return Contains(info.sprite.rect, entry.waist - offset / scale);
        }

        public static SpriteAlignmentSettingsSO.ImportBackup Capture(SpriteInfo info)
        {
            return new SpriteAlignmentSettingsSO.ImportBackup
            {
                guid = AssetDatabase.AssetPathToGUID(info.path), spriteId = info.sprite.spriteID.ToString(),
                pixelsPerUnit = info.importer.spritePixelsPerUnit, pivot = info.sprite.pivot, alignment = info.sprite.alignment
            };
        }

        public static void Apply(SpriteInfo info, float pixelsPerUnit, Vector2 pivot, UnityEngine.SpriteAlignment alignment = UnityEngine.SpriteAlignment.Custom)
        {
            ISpriteEditorDataProvider provider = GetProvider(info.importer);
            SpriteRect[] sprites = provider.GetSpriteRects();
            if (sprites.Length != 1 || sprites[0].spriteID != info.sprite.spriteID)
                throw new InvalidOperationException($"스프라이트 구성이 변경됐습니다. 목록을 새로고침하세요: {info.path}");

            sprites[0].pivot = pivot;
            sprites[0].alignment = alignment;
            provider.SetSpriteRects(sprites);
            provider.Apply();
            info.importer.spritePixelsPerUnit = pixelsPerUnit;
            info.importer.SaveAndReimport();
        }

        public static void Restore(SpriteAlignmentSettingsSO.ImportBackup backup)
        {
            SpriteInfo info = Load(backup.guid);
            if (!info.IsSupported || info.sprite.spriteID.ToString() != backup.spriteId)
                throw new InvalidOperationException($"원래 스프라이트를 찾을 수 없습니다: {info.path}");
            Apply(info, backup.pixelsPerUnit, backup.pivot, backup.alignment);
        }
    }
}
