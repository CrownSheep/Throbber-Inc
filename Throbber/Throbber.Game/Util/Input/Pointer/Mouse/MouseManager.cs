using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using static Microsoft.Xna.Framework.Input.Mouse;

namespace Snake.Util.Input.Pointer.Mouse;

public static class MouseManager
{
    private const int SCROLL_UNIT = 120;

    private static MouseState mouseState, oldMouseState;

    public static void Update()
    {
        oldMouseState = mouseState;
        mouseState = GetState();
    }

    private static ButtonState GetButtonState(PointerAction action, bool old = false)
    {
        return action switch
        {
            PointerAction.Primary => old ? oldMouseState.LeftButton : mouseState.LeftButton,
            PointerAction.Secondary => old ? oldMouseState.RightButton : mouseState.RightButton,
            PointerAction.Tertiary => old ? oldMouseState.MiddleButton : mouseState.MiddleButton,
            _ => old ? oldMouseState.LeftButton : mouseState.LeftButton
        };
    }

    public static float GetMouseX()
    {
        return mouseState.X;
    }

    public static float GetMouseY()
    {
        return mouseState.Y;
    }

    public static Vector2 GetMousePosition()
    {
        return new Vector2(mouseState.X, mouseState.Y);
    }

    public static int GetScrollWheelValue()
    {
        return mouseState.ScrollWheelValue / SCROLL_UNIT;
    }

    public static int GetOldScrollWheelValue()
    {
        return oldMouseState.ScrollWheelValue / SCROLL_UNIT;
    }

    public static int GetScrolledValue()
    {
        return GetScrollWheelValue() - GetOldScrollWheelValue();
    }

    public static ScrollDirection GetCurrentScrollDirection()
    {
        return Math.Sign(GetScrolledValue()) switch
        {
            1 => ScrollDirection.Up,
            -1 => ScrollDirection.Down,
            _ => ScrollDirection.None
        };
    }

    public static bool JustScrolledInDirection(ScrollDirection direction = ScrollDirection.None)
    {
        return direction switch
        {
            ScrollDirection.Up => GetScrollWheelValue() > GetOldScrollWheelValue(),
            ScrollDirection.Down => GetScrollWheelValue() < GetOldScrollWheelValue(),
            _ => GetScrollWheelValue() != GetOldScrollWheelValue()
        };
    }

    public static bool WasPointerEvent(PointerAction action, PointerState state)
    {
        switch (action)
        {
            case PointerAction.Primary:
                return state switch
                {
                    PointerState.Pressed => IsPointer(PointerState.Pressed, PointerAction.Primary) &&
                                            IsPointer(PointerState.Released, PointerAction.Primary, true),
                    PointerState.Released => IsPointer(PointerState.Released, PointerAction.Primary) &&
                                             IsPointer(PointerState.Pressed, PointerAction.Primary, true),
                    _ => false
                };
            case PointerAction.Secondary:
                return state switch
                {
                    PointerState.Pressed => IsPointer(PointerState.Pressed, PointerAction.Secondary) &&
                                            IsPointer(PointerState.Released, PointerAction.Secondary, true),
                    PointerState.Released => IsPointer(PointerState.Released, PointerAction.Secondary) &&
                                             IsPointer(PointerState.Pressed, PointerAction.Secondary, true),
                    _ => false
                };
        }

        return false;
    }

    public static PointerState GetStateFromAction(PointerAction action)
    {
        return action switch
        {
            PointerAction.Primary => ButtonStateToPointerState(GetButtonState(PointerAction.Primary)),
            PointerAction.Secondary => ButtonStateToPointerState(GetButtonState(PointerAction.Secondary)),
            PointerAction.Tertiary => ButtonStateToPointerState(GetButtonState(PointerAction.Tertiary)),
            _ => ButtonStateToPointerState(GetButtonState(PointerAction.Primary))
        };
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

    public static bool IsPointer(PointerState state, PointerAction button, bool old = false)
    {
        return ButtonStateToPointerState(GetButtonState(button, old)) == state;
    }

    private static PointerState ButtonStateToPointerState(ButtonState state)
    {
        return state switch
        {
            ButtonState.Pressed => PointerState.Pressed,
            ButtonState.Released => PointerState.Released,
        };
    }

    public static bool Inside(Rectangle bounds)
    {
        return bounds.Contains(new Vector2(mouseState.X, mouseState.Y));
    }
}