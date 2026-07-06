using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using Throbber.Entities;
using Throbber.Ext;
using Throbber.Graphics;
using Throbber.WindowData;

namespace Throbber.Windows;

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

public class Window
{
    public const int SPRITE_WIDTH = 64;
    public const int SPRITE_HEIGHT = 64;

    private const int COLUMNS = 9;
    public const int SCREEN_WIDTH = 96 * 2;
    public const int SCREEN_HEIGHT = 63 * 2;

    private const int PADDING_X = 50;
    private const int PADDING_Y = 100;
    private const int SPACING_X = 10;
    private const int SPACING_Y = 60;

    public WindowStats Stats { get; }
    public float Patience { get; set; } = 1f;
    public int DrawOrder { get; }
    public Entities.Throbber Throbber { get; private set; }

    private SpriteBatch spriteBatch;

    private AnimatedSprite networkGoodSprite;
    private AnimatedSprite networkOkSprite;
    private AnimatedSprite networkBadSprite;

    private AnimatedSprite smileyHappySprite;
    private AnimatedSprite smileyOkSprite;
    private AnimatedSprite smileyAngrySprite;

    private AnimatedSprite sunSprite;
    private AnimatedSprite moonSprite;
    private AnimatedSprite screenSprite;

    public Vector2 Position { get; set; }
    public Vector2 TargetPosition { get; set; }

    private float scale = 0f;
    private Vector2 renderScaleModifier = Vector2.One;
    private Vector2 shakeJitter = Vector2.Zero;
    private readonly Random random = new Random();
    
    public int GridIndex { get; set; }

    public Window(WindowStats stats)
    {
        Stats = stats;

        Throbber = new Entities.Throbber(Position + new Vector2(SCREEN_WIDTH / 2f, SCREEN_HEIGHT / 2f));
        Throbber.Weight = 1f / (Stats.Ms / 20f);

        networkGoodSprite = ThrobberGame.CreateThreeAnimatedSprite(ThrobberGame.networkSpritesheet, 64, 64, 0);
        networkOkSprite = ThrobberGame.CreateThreeAnimatedSprite(ThrobberGame.networkSpritesheet, 64, 64, 1);
        networkBadSprite = ThrobberGame.CreateThreeAnimatedSprite(ThrobberGame.networkSpritesheet, 64, 64, 2);

        smileyHappySprite = ThrobberGame.CreateThreeAnimatedSprite(ThrobberGame.smileySpritesheet, 64, 64, 0);
        smileyOkSprite = ThrobberGame.CreateThreeAnimatedSprite(ThrobberGame.smileySpritesheet, 64, 64, 1);
        smileyAngrySprite = ThrobberGame.CreateThreeAnimatedSprite(ThrobberGame.smileySpritesheet, 64, 64, 2);

        screenSprite = ThrobberGame.CreateAnimatedSprite(ThrobberGame.screenSpritesheet, 110, 72);
    }

    public void Update(GameTime gameTime, bool allowNewInteraction)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        scale = MathHelper.Lerp(scale, 1.0f, 10f * dt);

        if (Position == Vector2.Zero) {
            Position = TargetPosition;
        } else {
            Position = Vector2.Lerp(Position, TargetPosition, 8f * dt);
        }

        if (Throbber.IsDragging) {
            renderScaleModifier = Vector2.Lerp(renderScaleModifier, new Vector2(1.02f, 0.97f), 15f * dt);
        } else {
            renderScaleModifier = Vector2.Lerp(renderScaleModifier, Vector2.One, 12f * dt);
        }

        if (Patience < 0.4f) {
            shakeJitter = new Vector2(
                random.Next(-1, 2),
                random.Next(-1, 2)
            );
        } else {
            shakeJitter = Vector2.Zero;
        }

        if (!Throbber.IsDragging) {
            float msDifficultyFactor = 1.0f - (Stats.Ms / 100f * 0.75f);
            float baseSpeed = 0.05f;

            Mood currentMood = GetMoodForPatience(Patience);
            float moodSpike = currentMood switch
            {
                Mood.Angry => 1.52f,
                Mood.Ok => 1.25f,
                _ => 1.0f
            };

            
            Patience -= dt * baseSpeed * msDifficultyFactor * moodSpike;
            
            if (Throbber.Progress > 0 && Throbber.Progress < 1)
            {
                Throbber.Progress = Math.Max(0f, Throbber.Progress - dt * 0.05f); 
            }
        }

        Throbber.Position = Position + new Vector2(SCREEN_WIDTH / 2f, SCREEN_HEIGHT / 2f);
        Throbber.Update(gameTime, allowNewInteraction);

        UpdateSprites(gameTime);
    }

    public void Draw(SpriteBatch spriteBatch, GameTime gameTime)
    {
        Vector2 centerOrigin = new Vector2(SCREEN_WIDTH / 2f, SCREEN_HEIGHT / 2f);

        float finalScaleX = scale * renderScaleModifier.X;
        float finalScaleY = scale * renderScaleModifier.Y;

        Vector2 drawingPivot = Position + centerOrigin + shakeJitter;

        screenSprite.Draw(spriteBatch, drawingPivot, 0, 2f * finalScaleX);

        Vector2 windowTopLeft = drawingPivot - (centerOrigin * new Vector2(finalScaleX, finalScaleY));

        AnimatedSprite networkSprite = GetSpriteForNetworkStatus(Stats.NetworkStatus);
        networkSprite.Draw(spriteBatch,
            windowTopLeft + new Vector2(SCREEN_WIDTH - 32, SCREEN_HEIGHT - 32) * finalScaleX, 0, 0.5f * finalScaleX);

        Color barColor = GetColorForPatience(Patience);
        int barHeight = 30;

        Vector2 moodBarPos = new Vector2(windowTopLeft.X, windowTopLeft.Y + (SCREEN_HEIGHT + 5) * finalScaleY);

        spriteBatch.FillRectangle(moodBarPos.X, moodBarPos.Y, (SCREEN_WIDTH * Patience - 5) * finalScaleX,
            barHeight * finalScaleY, barColor);
        spriteBatch.DrawRoundedRectangleOutline(new Rectangle((int)moodBarPos.X, (int)moodBarPos.Y,
            (int)(SCREEN_WIDTH * finalScaleX), (int)(barHeight * finalScaleY)), 5, Color.Black, 5);

        AnimatedSprite moodSprite = GetSpriteForUserMood(GetMoodForPatience(Patience));
        moodSprite.Draw(spriteBatch, moodBarPos + new Vector2(0, 12f * finalScaleY), 0, 0.75f * finalScaleY);

        Throbber.Draw(spriteBatch, gameTime);

        spriteBatch.FillRectangle(windowTopLeft.X + 15 * finalScaleX, windowTopLeft.Y + 15 * finalScaleY,
            (SCREEN_WIDTH - 30) * finalScaleX, 5 * finalScaleY, Color.DarkGray);
        spriteBatch.FillRectangle(windowTopLeft.X + 15 * finalScaleX, windowTopLeft.Y + 15 * finalScaleY,
            (Throbber.Progress * SCREEN_WIDTH - 30) * finalScaleX, 5 * finalScaleY, Color.Blue);
    }

    private void UpdateSprites(GameTime gameTime)
    {
        networkGoodSprite.Update(gameTime);
        networkOkSprite.Update(gameTime);
        networkBadSprite.Update(gameTime);

        smileyHappySprite.Update(gameTime);
        smileyOkSprite.Update(gameTime);
        smileyAngrySprite.Update(gameTime);
        screenSprite.Update(gameTime);
    }

    private Color GetColorForPatience(float patience)
    {
        return patience switch
        {
            >= 0.7f => new Color(61, 255, 51),
            >= 0.4f => new Color(255, 242, 64),
            _ => new Color(255, 46, 46)
        };
    }

    private Mood GetMoodForPatience(float patience)
    {
        return patience switch
        {
            >= 0.7f => Mood.Happy,
            >= 0.4f => Mood.Ok,
            _ => Mood.Angry
        };
    }

    private AnimatedSprite GetSpriteForNetworkStatus(NetworkStatus status)
    {
        return status switch
        {
            NetworkStatus.Good => networkGoodSprite,
            NetworkStatus.Ok => networkOkSprite,
            _ => networkBadSprite
        };
    }

    private AnimatedSprite GetSpriteForUserMood(Mood mood)
    {
        return mood switch
        {
            Mood.Happy => smileyHappySprite,
            Mood.Ok => smileyOkSprite,
            _ => smileyAngrySprite
        };
    }
}