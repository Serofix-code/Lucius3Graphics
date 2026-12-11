using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Lucius3Graphics
{
    // The F9 menu. Looks like the trainer's menu, so the two fit together.
    internal class Menu : MonoBehaviour
    {
        internal static bool Open;
        Rect _window = new Rect(40, 40, 470, 640);
        Vector2 _scroll;
        bool _blockedInput;
        readonly List<BaseInputModule> _clicks = new List<BaseInputModule>();

        static readonly Color Text = new Color32(236, 228, 220, 255);
        static readonly Color Dim = new Color32(160, 148, 140, 255);
        static readonly Color Red = new Color32(196, 44, 36, 255);
        static GUIStyle _window_, _title, _label, _small, _head, _button, _on, _off, _row, _bar, _thumb;
        static Texture2D _white;

        static float Scale
        {
            get
            {
                float s = Settings.MenuScale.Value;
                return s > 0.1f ? Mathf.Clamp(s, 0.5f, 4f) : Mathf.Clamp(Screen.height / 1080f, 0.75f, 3f);
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(Settings.MenuKey.Value)) SetOpen(!Open);
            else if (Open && Input.GetKeyDown(KeyCode.Escape)) SetOpen(false);
        }

        void SetOpen(bool open)
        {
            if (open == Open) return;
            Open = open;
            Settings.File.SaveOnConfigSet = !open;
            if (open) return;
            Settings.File.Save();
            Look.ShowOriginal = false;
            Look.Instance.Refresh();
            GUIUtility.keyboardControl = 0;
            Unblock();
            // keep the pointer when a menu of the game itself is open
            bool pointer = !CameraManager.Get || CameraManager.Get.CameraState == CameraStates.MenuCamera || CameraManager.Get.CameraState == CameraStates.ActionCamera;
            Cursor.lockState = pointer ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = pointer;
            Input.ResetInputAxes();
        }

        void LateUpdate()
        {
            if (!Open) { Unblock(); return; }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // keeps clicks from reaching the game's own buttons underneath, the event system itself has to stay on
            if (EventSystem.current)
                foreach (var m in EventSystem.current.GetComponents<BaseInputModule>())
                    if (m.enabled) { m.enabled = false; _clicks.Add(m); }
            if (Game.Get && !Game.Get.inputOccupied) { Game.Get.inputOccupied = true; _blockedInput = true; }
        }

        void Unblock()
        {
            if (_blockedInput && Game.Get) Game.Get.inputOccupied = false;
            _blockedInput = false;
            foreach (var m in _clicks) if (m) m.enabled = true;
            _clicks.Clear();
        }

        static Texture2D Solid(Color32 c)
        {
            var t = new Texture2D(1, 1, TextureFormat.ARGB32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        static GUIStyle Make(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var s = new GUIStyle { fontSize = size, alignment = anchor, richText = true, font = GUI.skin.font };
            s.normal.textColor = color;
            return s;
        }

        static GUIStyle MakeButton(Color32 normal, Color32 hover, Color text)
        {
            var s = Make(13, text, TextAnchor.MiddleCenter);
            s.normal.background = Solid(normal);
            s.hover.background = s.active.background = Solid(hover);
            s.hover.textColor = s.active.textColor = Color.white;
            s.padding = new RectOffset(10, 10, 5, 5);
            s.margin = new RectOffset(2, 2, 2, 2);
            return s;
        }

        // textures can get lost on a level change, so this checks for that too
        static void Styles()
        {
            if (_window_ != null && _white) return;
            _white = Solid(Color.white);
            _window_ = new GUIStyle { padding = new RectOffset(14, 14, 12, 12) };
            _window_.normal.background = Solid(new Color32(18, 13, 13, 245));
            _title = Make(16, Text);
            _title.fontStyle = FontStyle.Bold;
            _label = Make(13, Text);
            _label.wordWrap = true;
            _small = Make(12, Dim);
            _small.wordWrap = true;
            _small.margin = new RectOffset(2, 2, 0, 4);
            _head = Make(14, Text);
            _head.fontStyle = FontStyle.Bold;
            _head.margin = new RectOffset(2, 2, 12, 5);
            _button = MakeButton(new Color32(52, 40, 38, 255), new Color32(84, 58, 54, 255), Text);
            _on = MakeButton(Red, new Color32(220, 66, 56, 255), Color.white);
            _on.fontStyle = FontStyle.Bold;
            _off = MakeButton(new Color32(44, 36, 35, 255), new Color32(84, 58, 54, 255), Dim);
            _row = new GUIStyle { padding = new RectOffset(10, 8, 6, 6), margin = new RectOffset(0, 0, 0, 3) };
            _row.normal.background = Solid(new Color32(30, 23, 22, 255));
            _bar = new GUIStyle { fixedHeight = 6, margin = new RectOffset(4, 4, 11, 8) };
            _bar.normal.background = Solid(new Color32(62, 48, 46, 255));
            _thumb = new GUIStyle { fixedHeight = 6, fixedWidth = 12, overflow = new RectOffset(0, 0, 4, 4) };
            _thumb.normal.background = _thumb.hover.background = _thumb.active.background = Solid(Red);
        }

        static void Toggle(ConfigEntry<bool> e, string name, string info = null)
        {
            GUILayout.BeginHorizontal(_row);
            GUILayout.BeginVertical();
            GUILayout.Label(name, _label);
            if (!string.IsNullOrEmpty(info)) GUILayout.Label(info, _small);
            GUILayout.EndVertical();
            GUILayout.Space(8);
            if (GUILayout.Button(e.Value ? "ON" : "OFF", e.Value ? _on : _off, GUILayout.Width(58), GUILayout.Height(28))) e.Value = !e.Value;
            GUILayout.EndHorizontal();
        }

        static void Slider(ConfigEntry<float> e, string name, string format = "0.00")
        {
            var range = e.Description.AcceptableValues as AcceptableValueRange<float>;
            float min = range != null ? range.MinValue : 0f, max = range != null ? range.MaxValue : 1f;
            GUILayout.BeginHorizontal(_row);
            GUILayout.Label(name, _label, GUILayout.Width(130));
            float next = GUILayout.HorizontalSlider(e.Value, min, max, _bar, _thumb);
            GUILayout.Label(next.ToString(format), _label, GUILayout.Width(44));
            if (GUILayout.Button("Reset", _button, GUILayout.Width(56))) next = (float)e.DefaultValue;
            GUILayout.EndHorizontal();
            if (Mathf.Abs(next - e.Value) > 1e-5f) e.Value = next;
        }

        static void Choice(ConfigEntry<int> e, string name, string[] options)
        {
            GUILayout.BeginHorizontal(_row);
            GUILayout.Label(name, _label, GUILayout.Width(130));
            for (int i = 0; i < options.Length; i++)
                if (GUILayout.Button(options[i], e.Value == i ? _on : _off)) e.Value = i;
            GUILayout.EndHorizontal();
        }

        void OnGUI()
        {
            if (!Open) return;
            Styles();
            GUI.depth = -1001;
            float s = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            _window.height = Mathf.Min(680, h - 20);
            _window.x = Mathf.Clamp(_window.x, 100 - _window.width, w - 100);
            _window.y = Mathf.Clamp(_window.y, 0, h - 40);
            _window = GUI.Window(0x4C47, _window, Draw, "", _window_);
        }

        void Draw(int id)
        {
            GUI.changed = false;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Lucius III Graphics", _title);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Settings.MenuKey.Value.ToString(), _small);
            if (GUILayout.Button("X", _button, GUILayout.Width(30))) SetOpen(false);
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll);
            Toggle(Settings.Enabled, "New look", "Off gives you the game exactly as it was");

            GUILayout.BeginHorizontal(_row);
            GUILayout.BeginVertical();
            GUILayout.Label("Compare", _label);
            GUILayout.Label("Hold the button to see the game's own look", _small);
            GUILayout.EndVertical();
            bool held = GUILayout.RepeatButton("HOLD", Look.ShowOriginal ? _on : _off, GUILayout.Width(58), GUILayout.Height(28));
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Repaint && held != Look.ShowOriginal) { Look.ShowOriginal = held; GUI.changed = true; }
            if (Event.current.type == EventType.MouseUp && Look.ShowOriginal) { Look.ShowOriginal = false; GUI.changed = true; }

            GUILayout.Label("Presets", _head);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Settings.PresetNames.Length; i++)
                if (GUILayout.Button(Settings.PresetNames[i], _button)) Settings.Preset(i);
            GUILayout.EndHorizontal();

            GUILayout.Label("Detail", _head);
            Toggle(Settings.FullTextures, "Full size textures", "The game's High preset loads them at half size");
            Choice(Settings.Shadows, "Shadows", new[] { "Game's", "Sharp", "Sharpest" });
            Slider(Settings.ShadowDistance, "Shadow distance", "0 m");
            Slider(Settings.ShadowDarkness, "Shadow darkness");
            Slider(Settings.DetailDistance, "Detail distance", "0.0x");

            GUILayout.Label("Lighting", _head);
            Toggle(Settings.AmbientOcclusion, "Ambient occlusion", "Soft shadow in corners and under things");
            Slider(Settings.AOStrength, "Strength");
            Toggle(Settings.BetterReflections, "Better reflections");
            Toggle(Settings.BetterVolumetrics, "Smoother light shafts");
            Slider(Settings.Haze, "Distance haze", "0.0000");

            GUILayout.Label("Look", _head);
            Toggle(Settings.Grade, "Bleak grade", "Colder and greyer, on top of the game's own grade");
            Slider(Settings.GradeStrength, "Grade strength");
            Slider(Settings.Saturation, "Color");
            Slider(Settings.Cold, "Cold");
            Slider(Settings.Contrast, "Contrast");
            Slider(Settings.Fade, "Fade brights");
            Slider(Settings.BlackLift, "Black lift", "0.000");
            Slider(Settings.Vignette, "Vignette");
            Slider(Settings.ColorFringe, "Color fringe");
            GUILayout.EndScrollView();

            if (GUI.changed) Look.Instance.Refresh(true);
            GUI.DragWindow(new Rect(0, 0, 10000, 30));
        }
    }
}
