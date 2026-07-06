using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input.Touch;

namespace Snake.Util.Input.Pointer.Touch;

public static class TouchManager
{
    private const int SECONDARY_CLICK_TIME = 200;
    
    private static TouchCollection touch;
    private static readonly Stopwatch holdTimer = Stopwatch.StartNew();

    private static bool stillHeldOver;
    private static bool culledHeldOver;
        
    static TouchManager() {
        holdTimer.Reset();
    }

    public static void Update()
    {
        touch = TouchPanel.GetState();
        HeldOver();
    }

    public static int GetFingerCount()
    {
        return touch.Count;
    }

    public static Vector2 GetFingerPosition(int fingerIndex = 0)
    {
        return !HasFinger() ? Vector2.Zero : touch[fingerIndex].Position;
    }

    public static float GetFingerX(int fingerIndex = 0)
    {
        return GetFingerPosition(fingerIndex).X;
    }

    public static float GetFingerY(int fingerIndex = 0)
    {
        return GetFingerPosition(fingerIndex).Y;
    }

    public static bool WasPointerEvent(PointerAction action, PointerState state)
    {
        if(!HasFinger())
            return false;

        return action switch
        {
            PointerAction.Primary => state switch
            {
                PointerState.Pressed => touch.First().State == TouchLocationState.Pressed,
                PointerState.Released => touch.First().State == TouchLocationState.Released && !stillHeldOver,
                _ => false
            },
            PointerAction.Secondary => state switch
            {
                PointerState.Pressed => culledHeldOver,
                PointerState.Released => WasPointerEvent(PointerAction.Primary, PointerState.Released) && stillHeldOver,
                _ => false
            },
            _ => false
        };
    }
    
    private static bool HeldOver(int time = SECONDARY_CLICK_TIME)
    {
        if (!HasFinger())
        {
            stillHeldOver = false;
            return false;
        }

        if (WasPointerEvent(PointerAction.Primary, PointerState.Pressed))
        {
            stillHeldOver = false;
            holdTimer.Restart();
        }
        
        culledHeldOver = false;

        if (holdTimer.ElapsedMilliseconds < time) return false;
        
        stillHeldOver = true;
        holdTimer.Reset();
        culledHeldOver = true;
        
        return true;
    }
    
    public static PointerState GetChangeState(PointerAction action)
    {
        switch (action)
        {
            case PointerAction.Primary:
                if (WasPointerEvent(PointerAction.Primary, PointerState.Pressed))
                {
                    return PointerState.Pressed;
                }

                if (WasPointerEvent(PointerAction.Primary, PointerState.Released))
                {
                    return PointerState.Released;
                }

                break;
            case PointerAction.Secondary:
                if (WasPointerEvent(PointerAction.Secondary, PointerState.Pressed))
                {
                    return PointerState.Pressed;
                }

                if (WasPointerEvent(PointerAction.Secondary, PointerState.Released))
                {
                    return PointerState.Released;
                }

                break;
            case PointerAction.Tertiary:
                if (WasPointerEvent(PointerAction.Tertiary, PointerState.Pressed))
                {
                    return PointerState.Pressed;
                }

                if (WasPointerEvent(PointerAction.Tertiary, PointerState.Released))
                {
                    return PointerState.Released;
                }

                break;
        }

        return PointerState.None;
    }
    
    private static bool HasFinger(TouchCollection panel)
    {
        return panel.Count > 0;
    }

    public static bool HasFinger()
    {
        return HasFinger(touch);
    }

    public static bool Inside(Rectangle bounds)
    {
        if(!HasFinger())
            return false;
        
        Rectangle rect = new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        
        return rect.Contains(new Vector2(GetFingerX(), GetFingerY()));
    }
}