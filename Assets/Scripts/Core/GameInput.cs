using System;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>可重绑的动作。移动的四个方向也在内。</summary>
    public enum GameAction
    {
        Fire, Dash, Interact, Active1, Active2, Pause,
        MoveUp, MoveDown, MoveLeft, MoveRight
    }

    public enum InputDevice { KeyboardMouse, Gamepad }

    /// <summary>
    /// 输入抽象层：键鼠 + 手柄，键位可重绑。
    ///
    /// 为什么要有这一层：原先键位（Q/E/F/Shift）散落在 6 个脚本里各写各的
    /// `Input.GetKeyDown`，既没法重绑，也没法接手柄 —— 而瞄准走的是
    /// `ScreenPointToRay(mousePosition)`，没有鼠标就完全不能玩。
    ///
    /// 手柄约定（右摇杆瞄准，双摇杆）：
    ///   A 射击 · B 冲刺 · X 交互 · LB / RB 主动道具 · Start 暂停
    /// 键鼠约定保持原样，且全部可在设置里改。
    /// </summary>
    public static class GameInput
    {
        private const string KeyPrefix = "roguelike_key_";

        /// <summary>右摇杆松开后继续保持朝向的时长，避免瞄一下立刻弹回鼠标。</summary>
        private const float StickAimHoldSeconds = 0.7f;
        private const float AimDeadzone = 0.25f;
        private const float MoveDeadzone = 0.2f;

        private static readonly KeyCode[] Defaults =
        {
            KeyCode.Mouse0,    // Fire
            KeyCode.LeftShift, // Dash
            KeyCode.F,         // Interact
            KeyCode.Q,         // Active1
            KeyCode.E,         // Active2
            KeyCode.Escape,    // Pause
            KeyCode.W,         // MoveUp
            KeyCode.S,         // MoveDown
            KeyCode.A,         // MoveLeft
            KeyCode.D,         // MoveRight
        };

        // 手柄按钮（固定，不参与重绑）：A / B / X / LB / RB / Start
        private static readonly KeyCode[] PadButtons =
        {
            KeyCode.JoystickButton0,   // Fire
            KeyCode.JoystickButton1,   // Dash
            KeyCode.JoystickButton2,   // Interact
            KeyCode.JoystickButton4,   // Active1
            KeyCode.JoystickButton5,   // Active2
            KeyCode.JoystickButton7,   // Pause
            KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
        };

        private static readonly KeyCode[] AltKeys =
        {
            KeyCode.Space,      // Fire 的固定备用键
            KeyCode.RightShift, // Dash 的固定备用键
            KeyCode.None, KeyCode.None, KeyCode.None, KeyCode.None,
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
        };

        private static readonly KeyCode[] Bound = new KeyCode[Defaults.Length];
        private static bool loaded;

        private static Vector2 stickMove;
        private static Vector2 stickAim;
        private static Vector3 lastStickDir;
        private static float stickAimUntil;
        private static InputDevice lastDevice = InputDevice.KeyboardMouse;
        private static float lastPadUseTime = -999f;

        // 测试用注入：手柄数量为零的机器上也能量到双摇杆那半边逻辑
        private static bool hasOverride;
        private static Vector2 overrideMove;
        private static Vector2 overrideAim;

        private static bool? axesReady;

        /// <summary>
        /// InputManager 里有没有登记 JoyMoveX/JoyAimX 这几个轴。
        /// 编辑器是启动时读 ProjectSettings 的，外部改完后没重启就会是未登记状态：
        /// 那种情况下 GetAxisRaw 每帧抛 ArgumentException，先探一次再决定读不读。
        /// </summary>
        public static bool AxesReady
        {
            get
            {
                if (axesReady.HasValue) return axesReady.Value;
                try
                {
                    Input.GetAxisRaw("JoyMoveX");
                    Input.GetAxisRaw("JoyAimX");
                    axesReady = true;
                }
                catch (System.ArgumentException)
                {
                    axesReady = false;
                    Debug.LogWarning("[GameInput] InputManager 未登记摇杆轴，手柄输入暂不可用（重启编辑器后生效）。");
                }
                return axesReady.Value;
            }
        }

        public static InputDevice LastDevice => lastDevice;

        /// <summary>绑定表版本号：改一次加一，UI 靠它刷新键位提示。</summary>
        public static int Revision { get; private set; }

        /// <summary>右摇杆正在瞄准中（UI 用它把准星换掉）。</summary>
        public static bool GamepadAiming => Time.unscaledTime < stickAimUntil;

        // ---------------------------------------------------------------- 绑定表

        public static KeyCode KeyFor(GameAction action) => Bound[(int)action];

        public static bool IsDefault(GameAction action) => KeyFor(action) == Defaults[(int)action];

        public static bool AnyRebound()
        {
            EnsureLoaded();
            for (int i = 0; i < Bound.Length; i++)
            {
                if (Bound[i] != Defaults[i]) return true;
            }
            return false;
        }

        /// <summary>
        /// 改绑。目标键已被别的动作占用时交换，绝不让两个动作指向同一个键。
        /// </summary>
        public static void Rebind(GameAction action, KeyCode key)
        {
            EnsureLoaded();
            if (key == KeyCode.None) return;

            int index = (int)action;
            for (int i = 0; i < Bound.Length; i++)
            {
                if (i != index && Bound[i] == key) Bound[i] = Bound[index];
            }

            Bound[index] = key;
            Save();
            Revision++;
        }

        public static void ResetBindings()
        {
            EnsureLoaded();
            Array.Copy(Defaults, Bound, Defaults.Length);
            Save();
            Revision++;
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            for (int i = 0; i < Bound.Length; i++)
            {
                Bound[i] = (KeyCode)PlayerPrefs.GetInt(KeyPrefix + ((GameAction)i).ToString(), (int)Defaults[i]);
            }
        }

        private static void Save()
        {
            for (int i = 0; i < Bound.Length; i++)
            {
                PlayerPrefs.SetInt(KeyPrefix + ((GameAction)i).ToString(), (int)Bound[i]);
            }
            PlayerPrefs.Save();
        }

        /// <summary>键位显示名（设置界面用）。</summary>
        public static string Label(GameAction action)
        {
            var key = KeyFor(action);
            switch (key)
            {
                case KeyCode.Mouse0: return "鼠标左键";
                case KeyCode.Mouse1: return "鼠标右键";
                case KeyCode.Mouse2: return "鼠标中键";
                case KeyCode.LeftShift: return "左 Shift";
                case KeyCode.RightShift: return "右 Shift";
                case KeyCode.LeftControl: return "左 Ctrl";
                case KeyCode.Space: return "空格";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.Escape: return "Esc";
                case KeyCode.Return: return "Enter";
                case KeyCode.Tab: return "Tab";
                default: return key.ToString();
            }
        }

        public static string PadLabel(GameAction action)
        {
            switch (action)
            {
                case GameAction.Fire: return "A";
                case GameAction.Dash: return "B";
                case GameAction.Interact: return "X";
                case GameAction.Active1: return "LB";
                case GameAction.Active2: return "RB";
                case GameAction.Pause: return "Start";
                default: return "";
            }
        }

        // ---------------------------------------------------------------- 每帧采样

        /// <summary>由 GameInputDriver 每帧调用一次。</summary>
        internal static void Sample()
        {
            EnsureLoaded();

            Vector2 padMove = Vector2.zero;
            Vector2 padAim = Vector2.zero;
            bool padActive = false;

            // 始终读一次：没接手柄时返回 0，同时能立刻暴露 InputManager 里轴配错的错误
            if (JoystickConnected || hasOverride) padActive = true;

            if (AxesReady)
            {
                padMove = new Vector2(Input.GetAxisRaw("JoyMoveX"), Input.GetAxisRaw("JoyMoveY"));
                padAim = new Vector2(Input.GetAxisRaw("JoyAimX"), Input.GetAxisRaw("JoyAimY"));
            }

            if (padMove.magnitude < MoveDeadzone) padMove = Vector2.zero;
            else padMove = padMove.normalized * Mathf.Clamp01(padMove.magnitude);

            if (padAim.magnitude < AimDeadzone) padAim = Vector2.zero;
            else padAim = padAim.normalized * Mathf.Clamp01(padAim.magnitude);

            if (padMove != Vector2.zero || padAim != Vector2.zero || AnyPadButtonHeld()) padActive = true;

            if (hasOverride)
            {
                padMove = overrideMove;
                padAim = overrideAim;
                padActive = true;
            }

            stickMove = padMove;
            stickAim = padAim;

            if (padAim != Vector2.zero)
            {
                lastStickDir = new Vector3(padAim.x, 0f, padAim.y);
                stickAimUntil = Time.unscaledTime + StickAimHoldSeconds;
            }

            if (padActive)
            {
                lastPadUseTime = Time.unscaledTime;
                lastDevice = InputDevice.Gamepad;
            }
            else if (Time.unscaledTime - lastPadUseTime > 0.25f && MouseMoved())
            {
                lastDevice = InputDevice.KeyboardMouse;
            }
        }

        private static Vector3 previousMouse;
        private static bool hasPreviousMouse;

        private static bool MouseMoved()
        {
            var now = Input.mousePosition;
            bool moved = hasPreviousMouse && (now - previousMouse).sqrMagnitude > 4f;
            previousMouse = now;
            hasPreviousMouse = true;
            return moved;
        }

        public static bool JoystickConnected => Input.GetJoystickNames().Length > 0;

        private static bool AnyPadButtonHeld()
        {
            for (int i = 0; i < PadButtons.Length; i++)
            {
                var b = PadButtons[i];
                if (b != KeyCode.None && Input.GetKey(b)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- 查询

        public static Vector2 Move
        {
            get
            {
                EnsureLoaded();
                Vector2 keys = Vector2.zero;
                if (Input.GetKey(Bound[(int)GameAction.MoveUp]) || Input.GetKey(AltKeys[(int)GameAction.MoveUp])) keys.y += 1f;
                if (Input.GetKey(Bound[(int)GameAction.MoveDown]) || Input.GetKey(AltKeys[(int)GameAction.MoveDown])) keys.y -= 1f;
                if (Input.GetKey(Bound[(int)GameAction.MoveRight]) || Input.GetKey(AltKeys[(int)GameAction.MoveRight])) keys.x += 1f;
                if (Input.GetKey(Bound[(int)GameAction.MoveLeft]) || Input.GetKey(AltKeys[(int)GameAction.MoveLeft])) keys.x -= 1f;

                Vector2 result = keys.sqrMagnitude > 1f ? keys.normalized : keys;
                if (stickMove != Vector2.zero) result += stickMove;

                return result.sqrMagnitude > 1f ? result.normalized : result;
            }
        }

        public static bool FireHeld => DownOrHeld(GameAction.Fire, false);
        public static bool DashPressed => DownOrHeld(GameAction.Dash, true);
        public static bool InteractPressed => DownOrHeld(GameAction.Interact, true);
        public static bool ActivePressed(int slot) => DownOrHeld(slot == 0 ? GameAction.Active1 : GameAction.Active2, true);
        public static bool PausePressed => DownOrHeld(GameAction.Pause, true);

        private static bool DownOrHeld(GameAction action, bool down)
        {
            EnsureLoaded();
            var key = Bound[(int)action];
            var alt = AltKeys[(int)action];
            var pad = PadButtons[(int)action];

            if (down)
            {
                return (key != KeyCode.None && Input.GetKeyDown(key))
                    || (alt != KeyCode.None && Input.GetKeyDown(alt))
                    || (pad != KeyCode.None && Input.GetKeyDown(pad));
            }

            return (key != KeyCode.None && Input.GetKey(key))
                || (alt != KeyCode.None && Input.GetKey(alt))
                || (pad != KeyCode.None && Input.GetKey(pad));
        }

        /// <summary>
        /// 瞄准方向（世界空间单位向量，y 恒为 0）。
        /// 右摇杆优先；否则用鼠标射线打到玩家所在水平面。返回 false 表示两者都没拿到。
        /// </summary>
        public static bool TryAimDirection(Vector3 origin, Camera cam, out Vector3 direction)
        {
            direction = Vector3.forward;

            // 摇杆：相机相对（右 = +x，前 = +y）
            if (stickAim.sqrMagnitude > 0.04f || GamepadAiming)
            {
                Vector3 dir = lastStickDir;
                if (dir.sqrMagnitude > 0.04f)
                {
                    if (cam != null)
                    {
                        Vector3 fwd = cam.transform.forward; fwd.y = 0f; fwd.Normalize();
                        Vector3 right = cam.transform.right; right.y = 0f; right.Normalize();
                        dir = right * lastStickDir.x + fwd * lastStickDir.z;
                    }
                    direction = dir.normalized;
                    return true;
                }
            }

            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, origin);
            if (!plane.Raycast(ray, out float dist)) return false;

            Vector3 point = ray.GetPoint(dist);
            Vector3 flat = point - origin;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) return false;

            direction = flat.normalized;
            return true;
        }

        // ---------------------------------------------------------------- 测试注入

        /// <summary>无手柄机器上的确定性注入（drill 用）。传零向量即清掉。</summary>
        public static void SetOverride(Vector2 move, Vector2 aim)
        {
            hasOverride = true;
            overrideMove = move;
            overrideAim = aim;
        }

        public static void ClearOverride()
        {
            hasOverride = false;
            overrideMove = Vector2.zero;
            overrideAim = Vector2.zero;
        }
    }

    /// <summary>每帧供一次输入采样；懒创建，不占场景物件。</summary>
    public class GameInputDriver : MonoBehaviour
    {
        private static GameInputDriver instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("~GameInput");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameInputDriver>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void Update() => GameInput.Sample();
    }
}
