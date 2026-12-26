using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static CoreSystem.Editor.SpriteAlignment.SpriteAlignmentUtility;

namespace CoreSystem.Editor.SpriteAlignment
{
    public class SpriteAlignmentWindow : EditorWindow
    {
        private readonly Dictionary<string, SpriteInfo> _infos = new();
        private readonly List<string> _guids = new();
        private SpriteAlignmentSettingsSO Settings => SpriteAlignmentSettingsSO.instance;
        private string _selectedGuid;
        private Vector2 _listScroll;
        private Vector2 _sourcePan;
        private Vector2 _previewPan;
        private float _sourceZoom = 1f;
        private float _previewZoom = 1f;
        private float _referenceOpacity = 0.4f;
        private float _targetOpacity = 0.85f;
        private bool _showReference = true;
        private bool _showTarget = true;
        private int _previewTool;
        private int _dragControl;
        private int _dragKind;
        private int _undoGroup;
        private Vector2 _dragStart;
        private Vector2 _dragOffset;
        private Vector2 _dragWaist;
        private float _dragScale;
        private string _message;

        [MenuItem("Tools/Graphics/Sprite Alignment")]
        public static void Open()
        {
            var window = GetWindow<SpriteAlignmentWindow>("Sprite Alignment");
            window.minSize = new Vector2(1060f, 720f);
        }

        private void OnEnable()
        {
            minSize = new Vector2(1060f, 720f);
            EditorApplication.projectChanged += RefreshInfos;
            Undo.undoRedoPerformed += OnUndo;
            ScanFolder();
        }

        private void OnDisable()
        {
            EditorApplication.projectChanged -= RefreshInfos;
            Undo.undoRedoPerformed -= OnUndo;
            EndDrag();
            Settings.SaveSettings();
        }

        private void OnLostFocus() => EndDrag();
        private void OnUndo() { Settings.SaveSettings(); Repaint(); }
        private void RefreshInfos() { _infos.Clear(); Repaint(); }

        private SpriteInfo GetInfo(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;
            if (!_infos.TryGetValue(guid, out SpriteInfo info)) _infos.Add(guid, info = Load(guid));
            return info;
        }

        private void ScanFolder()
        {
            EndDrag();
            _infos.Clear();
            _guids.Clear();
            if (AssetDatabase.IsValidFolder(Settings.folder))
                _guids.AddRange(AssetDatabase.FindAssets("t:Texture2D", new[] { Settings.folder })
                    .OrderBy(guid => AssetDatabase.GUIDToAssetPath(guid)));
            foreach (string guid in _guids) Settings.GetEntry(guid);
            if (GetInfo(Settings.referenceGuid)?.texture == null)
            {
                string idle = _guids.FirstOrDefault(guid => AssetDatabase.GUIDToAssetPath(guid).EndsWith("_Idle.png", StringComparison.OrdinalIgnoreCase));
                SetReference(idle ?? _guids.FirstOrDefault());
            }
            if (!string.IsNullOrEmpty(Settings.referenceGuid) && !_guids.Contains(Settings.referenceGuid)) _guids.Insert(0, Settings.referenceGuid);
            if (!_guids.Contains(_selectedGuid)) Select(Settings.referenceGuid ?? _guids.FirstOrDefault());
            Settings.SaveSettings();
        }

        private void Select(string guid)
        {
            EndDrag();
            _selectedGuid = guid;
            _sourcePan = _previewPan = Vector2.zero;
            _sourceZoom = _previewZoom = 1f;
        }

        private void SetReference(string guid)
        {
            Undo.RecordObject(Settings, "Change alignment reference");
            Settings.referenceGuid = guid;
            SpriteInfo info = GetInfo(guid);
            if (info != null && info.IsSupported) Settings.referencePixelsPerUnit = info.importer.spritePixelsPerUnit;
            if (!string.IsNullOrEmpty(guid))
            {
                Settings.GetEntry(guid).included = true;
                if (!_guids.Contains(guid)) _guids.Insert(0, guid);
            }
            Settings.SaveSettings();
        }

        private void OnGUI()
        {
            DrawHeader();
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawList();
                using (new EditorGUILayout.VerticalScope()) DrawWorkspace();
            }
            DrawApplyControls();
        }

        private void DrawHeader()
        {
            EditorGUILayout.LabelField("포즈 정렬 · 기준점과 균일 배율", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(Settings.folder);
                var next = (DefaultAsset)EditorGUILayout.ObjectField("이미지 폴더", folder, typeof(DefaultAsset), false);
                if (next != folder && next != null && AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(next)))
                {
                    Undo.RecordObject(Settings, "Change alignment folder");
                    Settings.folder = AssetDatabase.GetAssetPath(next);
                    ScanFolder();
                }
                if (GUILayout.Button("새로고침", GUILayout.Width(85f))) ScanFolder();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                Texture2D reference = GetInfo(Settings.referenceGuid)?.texture;
                var next = (Texture2D)EditorGUILayout.ObjectField("기준 포즈", reference, typeof(Texture2D), false);
                if (next != reference)
                {
                    SetReference(next == null ? null : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(next)));
                    Select(Settings.referenceGuid);
                }
                if (GUILayout.Button("기준점 편집", GUILayout.Width(85f))) Select(Settings.referenceGuid);
            }
            EditorGUI.BeginChangeCheck();
            float ppu = EditorGUILayout.FloatField(new GUIContent("기준 PPU", "기준 포즈의 게임 내 크기입니다. 값이 커질수록 캐릭터가 작아집니다."), Settings.referencePixelsPerUnit);
            if (EditorGUI.EndChangeCheck() && float.IsFinite(ppu))
            {
                Undo.RecordObject(Settings, "Change reference PPU");
                Settings.referencePixelsPerUnit = Mathf.Max(0.01f, ppu);
                Settings.SaveSettings();
            }
            EditorGUILayout.HelpBox("① 기준 포즈의 허리 중심 클릭 → ② 각 포즈의 같은 기준점 클릭 → ③ 겹쳐보며 배율·위치 보정 → ④ PPU·피벗 적용\n전체 이미지 높이나 뻗은 팔에 크기를 맞추지 마세요. 머리·몸통을 비교하면 숙이거나 기울어진 자세를 유지할 수 있습니다.", MessageType.Info);
        }

        private void DrawList()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(210f)))
            {
                EditorGUILayout.LabelField("포즈 목록 / 적용 체크", EditorStyles.boldLabel);
                _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
                foreach (string guid in _guids)
                {
                    var entry = Settings.GetEntry(guid);
                    SpriteInfo info = GetInfo(guid);
                    bool isReference = guid == Settings.referenceGuid;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(!info.IsSupported || isReference))
                        {
                            bool included = EditorGUILayout.Toggle(isReference || entry.included, GUILayout.Width(16f));
                            if (included != entry.included && !isReference)
                            {
                                Undo.RecordObject(Settings, "Include alignment pose");
                                entry.included = included;
                                Settings.SaveSettings();
                            }
                        }
                        string name = info.texture != null ? info.texture.name : "삭제된 이미지";
                        if (GUILayout.Toggle(_selectedGuid == guid, new GUIContent((isReference ? "★ " : "") + name, info.path), "Button") && _selectedGuid != guid) Select(guid);
                    }
                    string state = !info.IsSupported ? "단일 스프라이트 필요" : !IsCalibrated(entry, info) ? "허리 기준점 필요" : CanApply(entry, info, isReference) ? "정렬 준비됨" : "위치 보정 범위 초과";
                    EditorGUILayout.LabelField(state, EditorStyles.miniLabel);
                    GUILayout.Space(5f);
                }
                EditorGUILayout.EndScrollView();
                EditorGUILayout.LabelField("팔만 있는 파츠는 체크 해제", EditorStyles.miniLabel);
            }
        }

        private void DrawWorkspace()
        {
            SpriteInfo target = GetInfo(_selectedGuid);
            if (target == null || target.texture == null) { EditorGUILayout.LabelField("폴더와 기준 포즈를 선택하세요."); return; }
            EditorGUILayout.LabelField(target.texture.name, EditorStyles.boldLabel);
            if (!target.IsSupported) { EditorGUILayout.HelpBox(target.error, MessageType.Info); return; }
            var entry = Settings.GetEntry(_selectedGuid);
            bool isReference = _selectedGuid == Settings.referenceGuid;
            DrawAdjustmentControls(entry, isReference);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.MinWidth(230f)))
                {
                    EditorGUILayout.LabelField("원본 · 허리 기준점 지정", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("좌클릭: 기준점 / 휠: 확대 / 우드래그: 화면 이동", EditorStyles.miniLabel);
                    DrawSource(target, entry, CanvasRect());
                    if (GUILayout.Button("원본 화면 맞춤")) { _sourceZoom = 1f; _sourcePan = Vector2.zero; }
                }
                using (new EditorGUILayout.VerticalScope(GUILayout.MinWidth(300f)))
                {
                    EditorGUILayout.LabelField("게임 적용 미리보기 · 기준 포즈 겹쳐보기", EditorStyles.boldLabel);
                    _previewTool = GUILayout.Toolbar(_previewTool, new[] { "위치 이동", "균일 배율", "기준점 수정" });
                    DrawPreview(target, entry, CanvasRect());
                    if (GUILayout.Button("미리보기 화면 맞춤")) { _previewZoom = 1f; _previewPan = Vector2.zero; }
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                _showReference = EditorGUILayout.ToggleLeft("기준 표시", _showReference, GUILayout.Width(75f));
                _referenceOpacity = GUILayout.HorizontalSlider(_referenceOpacity, 0f, 1f);
                _showTarget = EditorGUILayout.ToggleLeft("대상 표시", _showTarget, GUILayout.Width(75f));
                _targetOpacity = GUILayout.HorizontalSlider(_targetOpacity, 0f, 1f);
            }
            if (IsCalibrated(entry, target))
            {
                float scale = isReference ? 1f : entry.uniformScale;
                Vector2 pivot = GetPivot(target.sprite.rect, entry.waist, scale, isReference ? Vector2.zero : entry.offset);
                EditorGUILayout.LabelField($"적용 PPU {GetPixelsPerUnit(Settings.referencePixelsPerUnit, scale):F2} · 피벗 {pivot:F3} · 원본 {target.sourceSize.x:0} × {target.sourceSize.y:0}", EditorStyles.miniLabel);
                if (!CanApply(entry, target, isReference)) EditorGUILayout.HelpBox("위치 보정으로 피벗이 스프라이트 영역을 벗어났습니다. 보정값을 줄이거나 보정을 초기화하세요.", MessageType.Warning);
            }
            EditorGUILayout.LabelField("미리보기: 좌드래그로 도구 조작 · 휠 확대 · 우드래그로 화면 이동 · Ctrl+Z 되돌리기", EditorStyles.miniLabel);
        }

        private static Rect CanvasRect() => GUILayoutUtility.GetRect(100f, 100f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true), GUILayout.MinHeight(240f));

        private void DrawAdjustmentControls(SpriteAlignmentSettingsSO.Entry entry, bool isReference)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(isReference))
                {
                    EditorGUI.BeginChangeCheck();
                    float scale = EditorGUILayout.FloatField(new GUIContent("균일 배율", "원본 픽셀 대비 배율입니다. 가로·세로에 같은 값이 적용됩니다."), isReference ? 1f : entry.uniformScale);
                    if (EditorGUI.EndChangeCheck() && float.IsFinite(scale))
                    {
                        Undo.RecordObject(Settings, "Change pose scale");
                        entry.uniformScale = Mathf.Clamp(scale, 0.01f, 100f);
                        Settings.SaveSettings();
                    }
                    if (GUILayout.Button("−", GUILayout.Width(26f))) ChangeScale(entry, 1f / 1.01f);
                    if (GUILayout.Button("+", GUILayout.Width(26f))) ChangeScale(entry, 1.01f);
                }
                if (GUILayout.Button("보정 초기화", GUILayout.Width(95f)))
                {
                    Undo.RecordObject(Settings, "Reset pose adjustment");
                    entry.uniformScale = 1f;
                    entry.offset = Vector2.zero;
                    Settings.SaveSettings();
                }
            }
            using (new EditorGUI.DisabledScope(isReference))
            {
                EditorGUI.BeginChangeCheck();
                Vector2 offset = EditorGUILayout.Vector2Field(new GUIContent("위치 보정 (기준 px)", "기준 포즈의 픽셀 단위입니다. +X 오른쪽, +Y 위쪽."), isReference ? Vector2.zero : entry.offset);
                if (EditorGUI.EndChangeCheck() && float.IsFinite(offset.x) && float.IsFinite(offset.y))
                {
                    Undo.RecordObject(Settings, "Change pose offset");
                    entry.offset = offset;
                    Settings.SaveSettings();
                }
            }
            EditorGUI.BeginChangeCheck();
            Vector2 anchor = EditorGUILayout.Vector2Field("허리 기준점 (원본 px)", entry.waist);
            if (EditorGUI.EndChangeCheck()) SetAnchor(entry, GetInfo(_selectedGuid), anchor, true);
            if (isReference) EditorGUILayout.LabelField("기준 포즈는 배율 1 · 위치 보정 0으로 비교합니다.", EditorStyles.miniLabel);
        }

        private void ChangeScale(SpriteAlignmentSettingsSO.Entry entry, float multiplier)
        {
            Undo.RecordObject(Settings, "Change pose scale");
            entry.uniformScale = Mathf.Clamp(entry.uniformScale * multiplier, 0.01f, 100f);
            Settings.SaveSettings();
        }

        private void SetAnchor(SpriteAlignmentSettingsSO.Entry entry, SpriteInfo info, Vector2 point, bool recordUndo)
        {
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y)) return;
            if (recordUndo) Undo.RecordObject(Settings, "Set pose anchor");
            Rect rect = info.sprite.rect;
            entry.waist = new Vector2(Mathf.Clamp(point.x, rect.xMin, rect.xMax), Mathf.Clamp(point.y, rect.yMin, rect.yMax));
            entry.hasWaist = true;
            if (recordUndo) Settings.SaveSettings();
        }

        private static void DrawBackground(Rect area)
        {
            EditorGUI.DrawRect(area, new Color(0.16f, 0.17f, 0.19f));
            for (float y = 0; y < area.height; y += 24f)
                for (float x = 0; x < area.width; x += 24f)
                    if (((int)(x / 24f) + (int)(y / 24f)) % 2 == 0)
                        EditorGUI.DrawRect(new Rect(x, y, Mathf.Min(24f, area.width - x), Mathf.Min(24f, area.height - y)), new Color(0.21f, 0.22f, 0.24f));
        }

        private static void DrawCross(Vector2 point, Color color, float radius = 9f)
        {
            EditorGUI.DrawRect(new Rect(point.x - radius, point.y - 1f, radius * 2f, 2f), color);
            EditorGUI.DrawRect(new Rect(point.x - 1f, point.y - radius, 2f, radius * 2f), color);
        }

        private static void DrawTexture(SpriteInfo info, Rect rect, float opacity)
        {
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, opacity);
            Rect source = info.sprite.rect;
            GUI.DrawTextureWithTexCoords(rect, info.texture,
                new Rect(source.x / info.sourceSize.x, source.y / info.sourceSize.y, source.width / info.sourceSize.x, source.height / info.sourceSize.y), true);
            GUI.color = previous;
        }

        private void DrawSource(SpriteInfo info, SpriteAlignmentSettingsSO.Entry entry, Rect area)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, area);
            GUI.BeginClip(area);
            Rect local = new Rect(Vector2.zero, area.size);
            DrawBackground(local);
            Rect source = info.sprite.rect;
            float scale = Mathf.Min((local.width - 32f) / source.width, (local.height - 32f) / source.height) * _sourceZoom;
            Rect image = new Rect(local.center + _sourcePan - source.size * scale * 0.5f, source.size * scale);
            DrawTexture(info, image, 1f);
            if (entry.hasWaist)
            {
                Vector2 point = SourceToPreview(entry.waist, new Vector2(source.xMin, source.yMax), scale, Vector2.zero) + image.position;
                DrawCross(point, Color.yellow);
                GUI.Label(new Rect(point + new Vector2(10f, -22f), new Vector2(120f, 20f)), "허리 기준점");
            }
            else GUI.Label(new Rect(8f, 8f, local.width - 16f, 24f), "허리 중심을 클릭하세요", EditorStyles.whiteLabel);
            Event evt = Event.current;
            HandleNavigation(local, ref _sourceZoom, ref _sourcePan, control);
            if (evt.type == EventType.MouseDown && evt.button == 0 && local.Contains(evt.mousePosition) && image.Contains(evt.mousePosition)) BeginDrag(control, 1);
            if (GUIUtility.hotControl == control && _dragKind == 1 && (evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag))
            {
                Undo.RecordObject(Settings, "Set pose anchor");
                SetAnchor(entry, info, new Vector2((evt.mousePosition.x - image.x) / scale + source.xMin, source.yMax - (evt.mousePosition.y - image.y) / scale), false);
                evt.Use(); Repaint();
            }
            HandleMouseUp(control);
            GUI.EndClip();
        }

        private void DrawPreview(SpriteInfo target, SpriteAlignmentSettingsSO.Entry entry, Rect area)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, area);
            GUI.BeginClip(area);
            Rect local = new Rect(Vector2.zero, area.size);
            DrawBackground(local);
            SpriteInfo reference = GetInfo(Settings.referenceGuid);
            var referenceEntry = Settings.GetEntry(Settings.referenceGuid);
            bool isReference = _selectedGuid == Settings.referenceGuid;
            if (!IsCalibrated(referenceEntry, reference) || !IsCalibrated(entry, target))
            {
                GUI.Label(new Rect(12f, 12f, local.width - 24f, 70f), "기준 포즈와 대상 포즈의 허리 기준점을\n원본 화면에서 각각 클릭하세요.", EditorStyles.whiteLabel);
                GUI.EndClip();
                return;
            }
            float targetScale = isReference ? 1f : entry.uniformScale;
            Vector2 targetOffset = isReference ? Vector2.zero : entry.offset;
            Rect referenceRect = GetOverlayRect(reference.sprite.rect, referenceEntry.waist, 1f, Vector2.zero);
            Rect targetRect = GetOverlayRect(target.sprite.rect, entry.waist, targetScale, targetOffset);
            // 기준 포즈에 맞춘 고정 배율: 대상을 조절해도 카메라 크기는 변하지 않습니다.
            float viewScale = Mathf.Min((local.width - 64f) / referenceRect.width, (local.height - 64f) / referenceRect.height) * _previewZoom;
            Vector2 origin = local.center + _previewPan - referenceRect.center * viewScale;
            DrawCross(origin, new Color(0.6f, 0.6f, 0.6f), Mathf.Max(local.width, local.height));
            if (_showReference) DrawTexture(reference, new Rect(referenceRect.position * viewScale + origin, referenceRect.size * viewScale), _referenceOpacity);
            if (_showTarget) DrawTexture(target, new Rect(targetRect.position * viewScale + origin, targetRect.size * viewScale), _targetOpacity);
            DrawCross(origin, Color.cyan);
            if (!isReference) DrawCross(origin + new Vector2(targetOffset.x, -targetOffset.y) * viewScale, Color.yellow);
            GUI.Label(new Rect(8f, 8f, local.width - 16f, 20f), "청록: 기준 원점 · 노랑: 대상 허리", EditorStyles.whiteMiniLabel);
            Event evt = Event.current;
            HandleNavigation(local, ref _previewZoom, ref _previewPan, control);
            if (!isReference && _showTarget && evt.type == EventType.MouseDown && evt.button == 0 && local.Contains(evt.mousePosition))
            {
                BeginDrag(control, _previewTool + 2);
                _dragStart = evt.mousePosition;
                _dragOffset = entry.offset;
                _dragWaist = entry.waist;
                _dragScale = entry.uniformScale;
            }
            if (GUIUtility.hotControl == control && _dragKind >= 2 && _dragKind <= 4 && (evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag))
            {
                Undo.RecordObject(Settings, "Adjust pose alignment");
                Vector2 delta = (evt.mousePosition - _dragStart) / viewScale;
                if (_dragKind == 2) entry.offset = _dragOffset + new Vector2(delta.x, -delta.y);
                else if (_dragKind == 3) entry.uniformScale = Mathf.Clamp(_dragScale * Mathf.Exp((_dragStart.y - evt.mousePosition.y) * 0.005f), 0.01f, 100f);
                else SetAnchor(entry, target, PreviewToSource((evt.mousePosition - origin) / viewScale, _dragWaist, _dragScale, _dragOffset), false);
                evt.Use(); Repaint();
            }
            HandleMouseUp(control);
            GUI.EndClip();
        }

        private void BeginDrag(int control, int kind)
        {
            GUIUtility.hotControl = control;
            GUIUtility.keyboardControl = 0;
            _dragControl = control;
            _dragKind = kind;
            if (kind >= 5) return;
            Undo.IncrementCurrentGroup();
            _undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Adjust pose alignment");
        }

        private void HandleNavigation(Rect local, ref float zoom, ref Vector2 pan, int control)
        {
            Event evt = Event.current;
            if (local.Contains(evt.mousePosition) && evt.type == EventType.ScrollWheel && GUIUtility.hotControl == 0)
            {
                float oldZoom = zoom;
                zoom = Mathf.Clamp(zoom * Mathf.Pow(1.12f, -evt.delta.y), 0.1f, 16f);
                pan = evt.mousePosition - local.center - (evt.mousePosition - local.center - pan) * (zoom / oldZoom);
                evt.Use(); Repaint();
            }
            if (local.Contains(evt.mousePosition) && evt.type == EventType.MouseDown && (evt.button == 1 || evt.button == 2))
            {
                BeginDrag(control, 5);
                evt.Use();
            }
            if (GUIUtility.hotControl == control && _dragKind == 5 && evt.type == EventType.MouseDrag)
            {
                pan += evt.delta;
                evt.Use(); Repaint();
            }
            if (local.Contains(evt.mousePosition) && evt.type == EventType.ContextClick) evt.Use();
        }

        private void HandleMouseUp(int control)
        {
            if (GUIUtility.hotControl != control || Event.current.type != EventType.MouseUp) return;
            EndDrag();
            Event.current.Use();
            Repaint();
        }

        private void EndDrag()
        {
            if (_dragControl == 0) return;
            if (GUIUtility.hotControl == _dragControl) GUIUtility.hotControl = 0;
            if (_dragKind < 5) Undo.CollapseUndoOperations(_undoGroup);
            _dragControl = _dragKind = 0;
            Settings.SaveSettings();
        }

        private void DrawApplyControls()
        {
            bool referenceReady = CanApply(Settings.GetEntry(Settings.referenceGuid), GetInfo(Settings.referenceGuid), true);
            var included = _guids.Where(guid => guid == Settings.referenceGuid || Settings.GetEntry(guid).included).ToList();
            var ready = included.Where(guid => CanApply(Settings.GetEntry(guid), GetInfo(guid), guid == Settings.referenceGuid)).ToList();
            EditorGUILayout.LabelField($"적용 가능 {ready.Count} / 체크된 {included.Count}개 · 기준점 누락/지원하지 않는 이미지/보정 범위 초과는 제외", EditorStyles.miniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!referenceReady || !CanApply(Settings.GetEntry(_selectedGuid), GetInfo(_selectedGuid), _selectedGuid == Settings.referenceGuid)))
                    if (GUILayout.Button("현재 포즈 + 기준 적용", GUILayout.Height(28f))) ApplyReady(new[] { Settings.referenceGuid, _selectedGuid }.Distinct().ToList());
                using (new EditorGUI.DisabledScope(!referenceReady || ready.Count == 0))
                    if (GUILayout.Button($"준비된 {ready.Count}개 적용", GUILayout.Height(28f))) ApplyReady(ready);
                using (new EditorGUI.DisabledScope(Settings.backups.Count == 0))
                    if (GUILayout.Button("마지막 적용 복원", GUILayout.Width(135f), GUILayout.Height(28f))) RestoreLast();
            }
            EditorGUILayout.LabelField("미리보기는 같은 Transform에서 Sprite를 교체한 결과입니다. Animator의 위치·배율 키가 있으면 추가로 영향을 줍니다.", EditorStyles.miniLabel);
            if (!string.IsNullOrEmpty(_message)) EditorGUILayout.HelpBox(_message, MessageType.Info);
        }

        private void ApplyReady(List<string> guids)
        {
            Settings.backups = guids.Select(guid => Capture(GetInfo(guid))).ToList();
            Settings.SaveSettings();
            try
            {
                foreach (string guid in guids)
                {
                    SpriteInfo info = GetInfo(guid);
                    var entry = Settings.GetEntry(guid);
                    bool isReference = guid == Settings.referenceGuid;
                    float scale = isReference ? 1f : entry.uniformScale;
                    Apply(info, GetPixelsPerUnit(Settings.referencePixelsPerUnit, scale), GetPivot(info.sprite.rect, entry.waist, scale, isReference ? Vector2.zero : entry.offset));
                }
                _message = $"{guids.Count}개 포즈의 PPU·피벗을 적용했습니다. 다시 적용해도 같은 정렬값을 사용합니다.";
            }
            catch (Exception exception) { _message = "적용이 중단됐습니다. 마지막 적용 복원으로 되돌릴 수 있습니다. " + exception.Message; Debug.LogException(exception); }
            RefreshInfos();
        }

        private void RestoreLast()
        {
            try
            {
                foreach (var backup in Settings.backups.ToArray())
                {
                    Restore(backup);
                    Settings.backups.Remove(backup);
                    Settings.SaveSettings();
                }
                _message = "마지막 적용 전 PPU·피벗을 복원했습니다. 편집 중인 정렬값은 유지됩니다.";
            }
            catch (Exception exception) { _message = "복원하지 못한 항목이 있습니다. " + exception.Message; Debug.LogException(exception); }
            RefreshInfos();
        }
    }
}
