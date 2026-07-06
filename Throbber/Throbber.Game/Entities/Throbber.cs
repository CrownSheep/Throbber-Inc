using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Snake.Util.Input.Pointer;
using Snake.Util.Input.Pointer.Mouse;
using Throbber.Graphics;

namespace Throbber.Entities;

public class Throbber
{
    public const int SPRITE_WIDTH = 100;
    public const int SPRITE_HEIGHT = 100;
    
    private const float MIN_GRAB_RADIUS = 18f;
    private const float MAX_GRAB_RADIUS = 30;
    
    private const float ROTATION_PER_CLICK_SOUND = 0.5f;

    public int DrawOrder { get; }
    public AnimatedSprite ThrobberSprite { get; private set; }
    public Vector2 Position { get; set; }
    public float Progress { get; set; }
    public float Weight { get; set; } = 1f;

    private float rotation;
    private bool isDragging;
    private float grabAngleOffset; 
    private float grabRadius;
    
    private Vector2 virtualMouseOffset = Vector2.Zero;
    
    public bool IsDragging => isDragging;

    private bool IsPointerDown => MouseManager.IsPointer(PointerState.Pressed, PointerAction.Primary);
    private Vector2 MousePosition => MouseManager.GetMousePosition();
    
    private Vector2 lastRawMousePosition = Vector2.Zero;

    private float soundRotationCounter = 0f;
    
    public Throbber(Vector2 initialPosition)
    {
        Position = initialPosition;
        CreateAnimation();
    }

    public void Update(GameTime gameTime, bool allowNewInteraction)
    {
        HandleInput(allowNewInteraction);
        
        if (isDragging)
        {
            UpdateDraggingPhysics();
        }

        ThrobberSprite.Update(gameTime);
    }

    private void HandleInput(bool allowNewInteraction)
    {
        float distance = Vector2.Distance(MousePosition, Position);
        bool isMouseOnThrobber = distance >= MIN_GRAB_RADIUS && distance <= MAX_GRAB_RADIUS;

        if (IsPointerDown && !isDragging && isMouseOnThrobber && allowNewInteraction)
        {
            isDragging = true;
            ThrobberGame.followMouse = false;
            grabRadius = distance;

            float mouseAngle = MathF.Atan2(MousePosition.Y - Position.Y, MousePosition.X - Position.X);
            grabAngleOffset = MathHelper.WrapAngle(mouseAngle - rotation);
            
            virtualMouseOffset = MousePosition - Position;
            GameSounds.GetSfx("click").Play();
            
            lastRawMousePosition = MousePosition; 
        }
        else if (!IsPointerDown && isDragging)
        {
            ReleaseDrag();
        }
    }

    public void ReleaseDrag()
    {
        if (isDragging)
        {
            isDragging = false;
            ThrobberGame.followMouse = true;
            
            ThrobberGame.mousePosition = Position + virtualMouseOffset;
            GameSounds.GetSfx("release")?.Play(0.5f, 0.1f, 0.0f);
        }
    }

    private void UpdateDraggingPhysics()
    {
        Vector2 currentRawMouse = MousePosition;
        
        Vector2 mouseDelta = currentRawMouse - lastRawMousePosition;
        
        lastRawMousePosition = currentRawMouse;

        Vector2 continuousVirtualMouse = (Position + virtualMouseOffset) + mouseDelta;
        
        float currentAngle = MathF.Atan2(continuousVirtualMouse.Y - Position.Y, continuousVirtualMouse.X - Position.X);
        float targetRotation = MathHelper.WrapAngle(currentAngle - grabAngleOffset);
        float angleDifference = MathHelper.WrapAngle(targetRotation - rotation);
        
        float rotationDelta = angleDifference * MathHelper.Clamp(Weight, 0.01f, 1f);
        rotation = MathHelper.WrapAngle(rotation + rotationDelta);

        Progress += rotationDelta / MathHelper.TwoPi / 5f;
        Progress = Math.Max(0, Progress);
        
        soundRotationCounter += Math.Abs(rotationDelta);
        if (soundRotationCounter >= ROTATION_PER_CLICK_SOUND)
        {
            soundRotationCounter = 0f;
            float pitchMod = MathHelper.Clamp(1.0f - Weight, 0f, 0.5f) * -1f; 
            GameSounds.GetSfx("crank").Play(0.5f, pitchMod, 0.0f);
        }

        float visualHandAngle = rotation + grabAngleOffset;
        virtualMouseOffset = new Vector2(MathF.Cos(visualHandAngle), MathF.Sin(visualHandAngle)) * grabRadius;

        ThrobberGame.mousePosition = Position + virtualMouseOffset;
    }

    private float GetAngleToMouse()
    {
        Vector2 offset = MousePosition - Position;
        return MathF.Atan2(offset.Y, offset.X);
    }

    private void LockMouseToRing()
    {
        float visualHandAngle = rotation + grabAngleOffset;
        
        Vector2 lockMousePos = Position + new Vector2(
            MathF.Cos(visualHandAngle),
            MathF.Sin(visualHandAngle)
        ) * grabRadius;

        Mouse.SetPosition((int)lockMousePos.X, (int)lockMousePos.Y);
        ThrobberGame.mousePosition = lockMousePos;
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        ThrobberSprite.Draw(spriteBatch, Position, rotation, 0.65f);
    }

    public void CreateAnimation()
    {
        Texture2D spriteSheet = ThrobberGame.throbberSpritesheet;
        Vector2 centerOrigin = new Vector2(SPRITE_WIDTH / 2f, SPRITE_HEIGHT / 2f);

        Sprite sprite1 = new Sprite(spriteSheet, 0, 0, SPRITE_WIDTH, SPRITE_HEIGHT) { Origin = centerOrigin };
        Sprite sprite2 = new Sprite(spriteSheet, SPRITE_WIDTH, 0, SPRITE_WIDTH, SPRITE_HEIGHT) { Origin = centerOrigin };

        ThrobberSprite = new AnimatedSprite
        {
            ShouldLoop = true
        };

        ThrobberSprite.AddFrame(sprite1, 0f);
        ThrobberSprite.AddFrame(sprite2, 0.2f);
        ThrobberSprite.AddFrame(sprite1, 0.4f);
        ThrobberSprite.Play();
    }
}