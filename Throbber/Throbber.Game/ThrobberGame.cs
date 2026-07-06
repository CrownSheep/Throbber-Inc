using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;
using MonoGame.Extended.Screens;
using Snake.Util.Input.Keyboard;
using Snake.Util.Input.Pointer.Mouse;
using Throbber.Entities.Managers;
using Throbber.Graphics;
using Throbber.Windows;

namespace Throbber;

public class ThrobberGame : Game
{
    protected GraphicsDeviceManager graphics;
    public SpriteBatch spriteBatch;
        
    private const int CURSOR_SPRITE_WIDTH = 64;
    private const int CURSOR_SPRITE_HEIGHT = 64;
    
    private readonly ScreenManager screenManager;

    private EntityManager entityManager;

    public static Texture2D throbberSpritesheet;
    public static Texture2D networkSpritesheet;
    public static Texture2D smileySpritesheet;
    public static Texture2D screenSpritesheet;
    public static Texture2D cursorSpritesheet;
    
    public static Texture2D sunSpritesheet;
    public static Texture2D moonSpritesheet;

    public static bool followMouse = true;

    private AnimatedSprite cursorSprite;
    
    public static Vector2 mousePosition;

    public static BitmapFont font;

    public ThrobberGame()
    {
        graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = false;
        graphics.IsFullScreen = true;
        graphics.SynchronizeWithVerticalRetrace = true;

        graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;

        entityManager = new EntityManager();
        screenManager = new ScreenManager();
    }

    protected override void Initialize()
    {
            
        Window.Title = "Throbber Inc";
        graphics.PreferredBackBufferWidth = 1920;
        graphics.PreferredBackBufferHeight = 1080;
        graphics.ApplyChanges();

        base.Initialize();
        
        screenManager.ShowScreen(new ConsoleWindow(this));
    }


    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);
        font = BitmapFont.FromFile(GraphicsDevice, "Content/font.fnt");
        
        GameSounds.Init(Content);

        throbberSpritesheet = Content.Load<Texture2D>("throbber_spritesheet");
        networkSpritesheet = Content.Load<Texture2D>("network_spritesheet");
        screenSpritesheet = Content.Load<Texture2D>("screen_spritesheet");
        cursorSpritesheet = Content.Load<Texture2D>("cursor_spritesheet");
        smileySpritesheet = Content.Load<Texture2D>("smiley_spritesheet");
        sunSpritesheet = Content.Load<Texture2D>("sun_spritesheet");
        moonSpritesheet = Content.Load<Texture2D>("moon_spritesheet");

        cursorSprite = CreateAnimatedSprite(cursorSpritesheet, CURSOR_SPRITE_WIDTH, CURSOR_SPRITE_HEIGHT);
    }

    public static AnimatedSprite CreateAnimatedSprite(Texture2D texture, int width, int height)
    {
        Sprite sprite1 = new Sprite(texture, 0, 0, width, height);
        sprite1.Origin = new Vector2(sprite1.Width / 2, sprite1.Height / 2);
        Sprite sprite2 = new Sprite(texture, width, 0, width, height);
        sprite2.Origin = new Vector2(sprite2.Width / 2, sprite2.Height / 2);
        AnimatedSprite animatedSprite = new AnimatedSprite();

        animatedSprite.AddFrame(sprite1, 0);
        animatedSprite.AddFrame(sprite2, 0.2f);
        animatedSprite.AddFrame(sprite1, 0.4f);
        animatedSprite.ShouldLoop = true;
        animatedSprite.Play();
        
        return animatedSprite;
    }
    
    public static AnimatedSprite CreateThreeAnimatedSprite(Texture2D texture, int width, int height, int index)
    {
        int x = index * width;
        Sprite sprite1 = new Sprite(texture, x, 0, width, height);
        sprite1.Origin = new Vector2(sprite1.Width / 2, sprite1.Height / 2);
        Sprite sprite2 = new Sprite(texture, x, height, width, height);
        sprite2.Origin = new Vector2(sprite2.Width / 2, sprite2.Height / 2);
        AnimatedSprite animatedSprite = new AnimatedSprite();

        animatedSprite.AddFrame(sprite1, 0);
        animatedSprite.AddFrame(sprite2, 0.2f);
        animatedSprite.AddFrame(sprite1, 0.4f);
        animatedSprite.ShouldLoop = true;
        animatedSprite.Play();
        
        return animatedSprite;
    }

    protected override void UnloadContent()
    {
        // TODO: Unload any non ContentManager content here
    }

    protected override void Update(GameTime gameTime)
    {
        MouseState mouseState = Mouse.GetState();
        KeyboardState keyboardState = Keyboard.GetState();
        GamePadState gamePadState = GamePad.GetState(PlayerIndex.One);

        if (keyboardState.IsKeyDown(Keys.Escape) ||
            keyboardState.IsKeyDown(Keys.Back) ||
            gamePadState.Buttons.Back == ButtonState.Pressed)
        {
            try
            {
                Exit();
            }
            catch (PlatformNotSupportedException)
            {
                /* ignore */
            }
        }
            
        KeyboardManager.Update();
        MouseManager.Update();
        if(followMouse)
            mousePosition = MouseManager.GetMousePosition();

        screenManager.Update(gameTime);
        entityManager.UpdateEntities(gameTime);
        cursorSprite.Update(gameTime);

        base.Update(gameTime);
    }


    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(7, 22, 71));

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        
        screenManager.Draw(gameTime);
            
        entityManager.DrawEntities(spriteBatch, gameTime);
        
        cursorSprite.Draw(spriteBatch, mousePosition + new Vector2(6, 8), 0, 0.5f);
                
        spriteBatch.End();

        base.Draw(gameTime);
    }
}