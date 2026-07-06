using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.BitmapFonts;
using MonoGame.Extended.Screens;
using Snake.Util.Input.Pointer;
using Snake.Util.Input.Pointer.Mouse;
using Throbber.Graphics;
using Throbber.WindowData;

namespace Throbber.Windows;

public class ConsoleWindow : GameScreen
{
    public const int WINDOW_WIDTH = 96 * 2;
    public const int WINDOW_HEIGHT = 63 * 2;

    private const int COLUMNS = 8;
    private const int PADDING_X = 50;
    private const int PADDING_Y = 100;
    private const int SPACING_X = 30;
    private const int SPACING_Y = 60;

    private const float SCROLL_SPEED = 40f;
    private const int SLIDER_WIDTH = 15;
    private const int SLIDER_PADDING_RIGHT = 10;
    private const int MIN_HANDLE_HEIGHT = 30;

    private const float TOTAL_REAL_SECONDS_PER_DAY = 143f;

    private const float SHIFT_DURATION_MINUTES = 8 * 60; // 480

    private const float GAME_MINUTES_PER_REAL_SECOND = SHIFT_DURATION_MINUTES / TOTAL_REAL_SECONDS_PER_DAY;

    private const float START_TIME_MINUTES = 9 * 60;
    
    private const int MAX_WINDOWS = 40;

    private readonly string[] clearTexts = ["Nice!", "Good Job!", "Amazing!"];
    

    private float CurrentSpawnInterval => Math.Max(0.5f, 2.5f - (currentDay * 0.5f));
    private Color BackgroundColor => new(245, 245, 245);
    private int CurrentGoalWindows => 8 + (int)Math.Pow(currentDay, 1.5);

    private int currentDay = 1;
    private float gameInMinutes = 0;
    
    private BannerState bannerState = BannerState.Hidden;
    private float bannerTimer = 0f;
    private float bannerX = 1000f;
    private string bannerText = "";

    private const float BANNER_SPEED = 3000f;
    private const float BANNER_HOLD_DURATION = 2.0f;
    private const float TARGET_CENTER_X = 1080f / 2f;

    private float spawnTimer = 0f;
    
    private readonly SpriteBatch spriteBatch;
    private readonly Random random;
    private readonly List<Window> windows = new();
    private readonly List<TextParticle> particles = new();

    private int completedWindows;

    private float visualCompletedWindows = 0f;

    private float scrollOffset;
    private float maxScrollOffset;
    private bool isDraggingSlider;
    private Rectangle sliderTrackRect;
    private Rectangle sliderHandleRect;

    private AnimatedSprite sunSprite;
    private AnimatedSprite moonSprite;
    
    private bool spawnWindows = true;
    private bool isAnyThrobberDragging = false;

    private float shakeIntensity = 0f;
    private Vector2 shakeOffset = Vector2.Zero;

    private SoundEffectInstance music;

    private bool IsGamePaused => bannerState != BannerState.Hidden;
    
    private GameState currentState = GameState.PressToStart;
    
    public ConsoleWindow(Game game) : base(game)
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);
        random = new Random();
        UpdateWhenInactive = true;

        moonSprite = ThrobberGame.CreateAnimatedSprite(ThrobberGame.moonSpritesheet, 64, 64);
        sunSprite = ThrobberGame.CreateAnimatedSprite(ThrobberGame.sunSpritesheet, 64, 64);

        music = GameSounds.GetSfx("music").CreateInstance();
        music.IsLooped = true;
        music.Volume = 0.0f; // 0.62

        currentState = GameState.PressToStart;
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float) gameTime.ElapsedGameTime.TotalSeconds;

        if (currentState == GameState.PressToStart)
        {
            if (MouseManager.IsPointer(PointerState.Pressed, PointerAction.Primary))
            {
                music.Play();
                TriggerDayBanner(1);
                currentState = GameState.Playing;
            }

            return;
        }

        if (currentState == GameState.GameOver)
        {
            for (int i = windows.Count - 1; i >= 0; i--)
            {
                Window window = windows[i];
                window.Throbber.ReleaseDrag();
            }

            return;
        }

        UpdateBannerAnimation(gameTime);

        if (IsGamePaused)
        {
            return;
        }

        UpdateScreenShake(dt);
        UpdateTimeSystem(gameTime);
        SpawnRandomWindows(gameTime);
        HandleScrollingAndSlider();
        UpdateWindows(gameTime);
        UpdateParticles(gameTime);
        UpdateSprites(gameTime);

        visualCompletedWindows = MathHelper.Lerp(visualCompletedWindows, completedWindows, 8f * dt);
    }

    public override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(BackgroundColor);

        Matrix shakeTransform = Matrix.CreateTranslation(shakeOffset.X, shakeOffset.Y, 0);
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: shakeTransform);

        if (currentState == GameState.PressToStart)
        {
            DrawStartScreen(gameTime);
        }
        else
        {
            DrawWindows(gameTime);
            DrawScrollbar();
            DrawParticles();
            DrawHUD();
            DrawDayBanner();
            DrawGameOverScreen(gameTime);
        }

        spriteBatch.End();
    }

    private void DrawStartScreen(GameTime gameTime)
    {
        BitmapFont font = ThrobberGame.font;

        string titleText = "THROBBER INC.";
        Vector2 titleSize = font.MeasureString(titleText);
        Vector2 titlePos = new Vector2(1920 / 2f, 1080 / 2f - 100);
        spriteBatch.DrawString(font, titleText, titlePos, Color.Black, 0f, titleSize / 2f, 3.0f, SpriteEffects.None,
            0f);

        string promptText = "CLICK ANYWHERE TO START";
        Vector2 promptSize = font.MeasureString(promptText);
        Vector2 promptPos = new Vector2(1920 / 2f, 1080 / 2f + 100);

        float alpha = (float) (Math.Cos(gameTime.TotalGameTime.TotalSeconds * 5.0) + 1.0) / 2.0f;
        Color promptColor = Color.DimGray * alpha;

        spriteBatch.DrawString(font, promptText, promptPos, promptColor, 0f, promptSize / 2f, 1.5f, SpriteEffects.None,
            0f);
    }

    private void UpdateScreenShake(float dt)
    {
        if (shakeIntensity > 0)
        {
            shakeOffset = new Vector2(
                (float)(random.NextDouble() * 2 - 1) * shakeIntensity,
                (float)(random.NextDouble() * 2 - 1) * shakeIntensity
            );
            shakeIntensity = Math.Max(0, shakeIntensity - dt * 25f);
        }
        else
        {
            shakeOffset = Vector2.Zero;
        }
    }

    private void TriggerScreenShake(float intensity)
    {
        shakeIntensity = intensity;
    }

    private Vector2 GetWindowPosition(int index)
    {
        int col = index % COLUMNS;
        int row = index / COLUMNS;

        return new Vector2(
            PADDING_X + col * (WINDOW_WIDTH + SPACING_X),
            PADDING_Y + row * (WINDOW_HEIGHT + SPACING_Y) - scrollOffset
        );
    }

    private void AdvanceToNextDay()
    {
        gameInMinutes = START_TIME_MINUTES;
        completedWindows = 0;
        visualCompletedWindows = 0;
        currentDay++;
        windows.Clear();
        spawnWindows = false;
        particles.Clear();
        GameSounds.GetSfx("next_day")?.Play();
        TriggerDayBanner(currentDay);
    }

    private void UpdateTimeSystem(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        gameInMinutes += dt * GAME_MINUTES_PER_REAL_SECOND;

        if (gameInMinutes >= 1020f)
        {
            if (completedWindows >= CurrentGoalWindows)
            {
                AdvanceToNextDay();
                music.Stop();
            }
            else
            {
                currentState = GameState.GameOver;
                music.Stop();
                GameSounds.GetSfx("gameover")?.Play();
            }
        }
    }

    private void TriggerDayBanner(int dayNumber)
    {
        bannerText = $"DAY {dayNumber}";
        bannerState = BannerState.SlidingIn;
        bannerX = -600f;
        bannerTimer = 0f;
    }

    private void UpdateSprites(GameTime gameTime)
    {
        moonSprite.Update(gameTime);
        sunSprite.Update(gameTime);
    }

    private void UpdateBannerAnimation(GameTime gameTime)
    {
        if (bannerState == BannerState.Hidden) return;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        switch (bannerState)
        {
            case BannerState.SlidingIn:
                bannerX += BANNER_SPEED * dt;
                if (bannerX >= TARGET_CENTER_X)
                {
                    bannerX = TARGET_CENTER_X;
                    bannerState = BannerState.Holding;
                    bannerTimer = 0f;
                }

                break;

            case BannerState.Holding:
                bannerTimer += dt;
                if (bannerTimer >= BANNER_HOLD_DURATION)
                {
                    bannerState = BannerState.SlidingOut;
                }

                break;

            case BannerState.SlidingOut:
                bannerX -= BANNER_SPEED * dt;
                if (bannerX < 0 - 600)
                {
                    bannerState = BannerState.Hidden;
                }

                spawnWindows = true;
                break;
        }
    }

    private void DrawDayBanner()
    {
        if (bannerState == BannerState.Hidden) return;

        BitmapFont font = ThrobberGame.font;
        Vector2 size = font.MeasureString(bannerText);
        Vector2 origin = size / 2f;
        Vector2 position = new Vector2(1920 / 2f, bannerX);

        spriteBatch.DrawString(font, bannerText, position, Color.Black, 0f, origin, 3.5f, SpriteEffects.None, 0f);
    }

    private void DrawGameOverScreen(GameTime gameTime)
    {
        if (currentState != GameState.GameOver) return;

        spriteBatch.FillRectangle(new Rectangle(0, 0, 1920, 1080), new Color(0, 0, 0, 180));

        BitmapFont font = ThrobberGame.font;
        string text = "YOU'RE FIRED.";
        Vector2 size = font.MeasureString(text);
        Vector2 origin = size / 2f;
        Vector2 position = new Vector2(1920 / 2f, 1080 / 2f);

        float pulse = (float)Math.Sin(gameTime.TotalGameTime.TotalSeconds * 8f);
        Color textColor = pulse > 0 ? Color.Red : new Color(180, 0, 0);

        spriteBatch.DrawString(font, text, position, textColor, 0f, origin, 5.0f, SpriteEffects.None, 0f);
    }

    private string FormatGameTime()
    {
        int totalMinutes = (int)gameInMinutes;
        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;
    
        string period = (hours >= 12) ? "PM" : "AM";

        int displayHour = hours % 12;
        if (displayHour == 0) displayHour = 12;

        return $"{displayHour}:{minutes:D2} {period}";
    }
    
    private void SpawnRandomWindows(GameTime gameTime)
    {
        int maxSimultaneousWindows = Math.Min(MAX_WINDOWS, 3 + (currentDay * 2));
        if (!spawnWindows || windows.Count >= maxSimultaneousWindows) return;

        float dt = (float) gameTime.ElapsedGameTime.TotalSeconds;
        spawnTimer += dt;

        if (spawnTimer >= CurrentSpawnInterval)
        {
            spawnTimer = 0f;

            if (random.NextDouble() < 0.75f)
            {
                HashSet<int> claimedSlots = new HashSet<int>();
                foreach (var w in windows)
                {
                    claimedSlots.Add(w.GridIndex);
                }

                int assignedSlot = -1;
                for (int s = 0; s < MAX_WINDOWS; s++)
                {
                    if (!claimedSlots.Contains(s))
                    {
                        assignedSlot = s;
                        break;
                    }
                }

                if (assignedSlot != -1)
                {
                    string[] sites = ["google.com", "github.com", "stackoverflow.com", "reddit.com"]; // unused
                    string randomSite = sites[random.Next(sites.Length)];
                    int baseDifficulty = Math.Max(0, random.Next(1, 100) - currentDay * 2);

                    Window newWindow = new Window(new WindowStats(baseDifficulty, randomSite));
                    newWindow.GridIndex = assignedSlot;
                    newWindow.TargetPosition = GetWindowPosition(assignedSlot);

                    windows.Add(newWindow);
                    GameSounds.GetSfx("spawn_window").Play(0.8f, 0.0f, 0.0f);
                }
            }
        }
    }

    private void UpdateWindows(GameTime gameTime)
    {
        bool isMouseDown = MouseManager.IsPointer(PointerState.Pressed, PointerAction.Primary);
        if (!isMouseDown)
        {
            isAnyThrobberDragging = false;
        }

        for (int i = windows.Count - 1; i >= 0; i--)
        {
            Window window = windows[i];
            bool allowNewInteraction = !isAnyThrobberDragging || window.Throbber.IsDragging;
            if (window.Throbber.IsDragging)
            {
                isAnyThrobberDragging = true;
            }

            if (window.Throbber.Progress >= 1)
            {
                Vector2 spawnPos = window.Position + new Vector2(WINDOW_WIDTH / 2f, WINDOW_HEIGHT / 2f);

                string text = clearTexts[random.Next(0, clearTexts.Length)];
                particles.Add(new TextParticle
                {
                    Position = spawnPos,
                    VelocityY = -50f,
                    Alpha = 1.0f,
                    Text = text,
                    Color = Color.LawnGreen
                });

                GameSounds.GetSfx("success").Play(0.7f, (float)(random.NextDouble() * 0.2 - 0.1), 0.0f);

                window.Throbber.ReleaseDrag();
                windows.RemoveAt(i);
                completedWindows++;
                isAnyThrobberDragging = false;

                if (completedWindows >= CurrentGoalWindows)
                {
                    AdvanceToNextDay();
                }

                return;
            }

            if (window.Patience <= 0)
            {
                Vector2 spawnPos = window.Position + new Vector2(WINDOW_WIDTH / 2f, WINDOW_HEIGHT / 2f);

                particles.Add(new TextParticle
                {
                    Position = spawnPos,
                    VelocityY = -30f,
                    Alpha = 1.0f,
                    Text = "FAILED",
                    Color = Color.Red
                });

                TriggerScreenShake(8f);

                GameSounds.GetSfx("fail").Play(0.8f, 0.0f, 0.0f);

                window.Throbber.ReleaseDrag();
                windows.RemoveAt(i);
                completedWindows = Math.Max(completedWindows - 1, 0);
                isAnyThrobberDragging = false;
            }

            window.Update(gameTime, allowNewInteraction);
        }
    }

    private void UpdateParticles(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        for (int i = particles.Count - 1; i >= 0; i--)
        {
            TextParticle p = particles[i];
            p.Position.Y += p.VelocityY * dt;
            p.Alpha -= 1.0f * dt;

            if (p.Alpha <= 0)
                particles.RemoveAt(i);
            else
                particles[i] = p;
        }
    }

    private void DrawParticles()
    {
        BitmapFont font = ThrobberGame.font;

        foreach (var p in particles)
        {
            Vector2 origin = font.MeasureString(p.Text) / 2f;
            Color particleColor = p.Color * p.Alpha;
            spriteBatch.DrawString(font, p.Text, p.Position, particleColor, 0f, origin, 0.75f, SpriteEffects.None, 0f);
        }
    }

    private void HandleScrollingAndSlider()
    {
        MouseState mouseState = Mouse.GetState();
        int viewportHeight = GraphicsDevice.Viewport.Height;
        int viewportWidth = GraphicsDevice.Viewport.Width;

        int totalRows = (int)Math.Ceiling((double)windows.Count / COLUMNS);
        int totalContentHeight =
            (PADDING_Y * 2) + (totalRows * WINDOW_HEIGHT) + (Math.Max(0, totalRows - 1) * SPACING_Y);
        maxScrollOffset = Math.Max(0, totalContentHeight - viewportHeight);

        int trackX = viewportWidth - SLIDER_WIDTH - SLIDER_PADDING_RIGHT;
        sliderTrackRect = new Rectangle(trackX, 10, SLIDER_WIDTH, viewportHeight);

        int handleHeight = viewportHeight;
        if (totalContentHeight > viewportHeight)
        {
            handleHeight = (int)((float)viewportHeight / totalContentHeight * viewportHeight);
            handleHeight = Math.Max(handleHeight, MIN_HANDLE_HEIGHT);
        }

        int maxHandleY = viewportHeight - handleHeight;
        int handleY = maxScrollOffset > 0 ? (int)((scrollOffset / maxScrollOffset) * maxHandleY) : 0;
        sliderHandleRect = new Rectangle(trackX, handleY, SLIDER_WIDTH, handleHeight);

        Point mousePos = new Point(mouseState.X, mouseState.Y);

        if (mouseState.LeftButton == ButtonState.Pressed)
        {
            if (!isDraggingSlider && (sliderHandleRect.Contains(mousePos) || sliderTrackRect.Contains(mousePos)))
            {
                isDraggingSlider = true;
            }

            if (isDraggingSlider && maxHandleY > 0)
            {
                float percentage = (float) (mouseState.Y - handleHeight / 2) / maxHandleY;
                scrollOffset = MathHelper.Clamp(percentage * maxScrollOffset, 0f, maxScrollOffset);
            }
        }
        else
        {
            isDraggingSlider = false;
        }

        if (!isDraggingSlider)
        {
            int scrollDelta = MouseManager.GetScrolledValue();
            if (scrollDelta != 0)
            {
                scrollOffset -= scrollDelta * SCROLL_SPEED;
            }
        }

        scrollOffset = MathHelper.Clamp(scrollOffset, 0f, maxScrollOffset);
    }

    private void DrawWindows(GameTime gameTime)
    {
        int viewportHeight = GraphicsDevice.Viewport.Height;

        for (int i = 0; i < windows.Count; i++)
        {
            Window window = windows[i];
            if (window.Position.Y + WINDOW_HEIGHT < 0 || window.Position.Y > viewportHeight)
            {
                continue;
            }

            window.Draw(spriteBatch, gameTime);
        }
    }

    private void DrawScrollbar()
    {
        if (!(maxScrollOffset > 0)) return;

        spriteBatch.FillRectangle(sliderTrackRect, new Color(0, 0, 0, 50));
        Color handleColor = isDraggingSlider ? Color.DarkGray : Color.LightGray;

        spriteBatch.FillRectangle(sliderHandleRect, handleColor);
        spriteBatch.DrawRectangle(sliderHandleRect, Color.Black, 1);
    }

    private void DrawHUD()
    {
        BitmapFont font = ThrobberGame.font;
        const int textY = 5;

        string dayText = $"Day {currentDay}";
        string timeText = FormatGameTime();
        string progressText = $"{completedWindows}/{CurrentGoalWindows}";

        float timeWidth = font.MeasureString(timeText).Width;
        float progressWidth = font.MeasureString(progressText).Width;
        float progressHeight = font.MeasureString(progressText).Height;

        float timeX = 1920 - (timeWidth + 65);
        float timeIconX = 1920 - 32;
        float progressX = 1920 / 2f - progressWidth * 0.8f / 2;

        spriteBatch.DrawString(font, dayText, new Vector2(20, textY), Color.Black);
        spriteBatch.DrawString(font, timeText, new Vector2(timeX, textY), Color.Black);
        
        if (gameInMinutes < 1020f) {
            sunSprite.Draw(spriteBatch, new Vector2(timeIconX, 32), 0, 0.75f);
        } else {
            moonSprite.Draw(spriteBatch, new Vector2(timeIconX, 32), 0, 0.75f);
        }

        Vector2 barPos = new Vector2(progressX - progressWidth * 0.8f / 2, textY + 15 + progressHeight / 2);
        Rectangle baseTrack = new Rectangle((int)barPos.X, (int)barPos.Y, (int)(progressWidth * 0.8f), 8);
        spriteBatch.FillRectangle(baseTrack, new Color(0, 0, 0, 40));

        float progressRatio = MathHelper.Clamp(visualCompletedWindows / CurrentGoalWindows, 0f, 1f);
        Rectangle fillTrack = new Rectangle((int)barPos.X, (int)barPos.Y, (int)(progressWidth * 0.8f * progressRatio), 9);
        spriteBatch.FillRectangle(fillTrack, Color.LimeGreen);

        spriteBatch.DrawString(font, progressText, new Vector2(progressX, textY + 15), Color.Black, 0f, 
            new Vector2(progressWidth, progressHeight) / 2, 0.75f, SpriteEffects.None,
            0f);
    }
}