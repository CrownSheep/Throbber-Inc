using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace Throbber;

public static class GameSounds
{
    private const string SPRITES_JSON_LOCATION = "Content/game_sounds.json";
    
    private static Dictionary<string, SoundEffect> soundEffects;
    private static ContentManager content;
    
    public static void Init(ContentManager contentManager)
    {
        content = contentManager;
    }

    public static SoundEffect Get(string name)
    {
        return soundEffects[name];
    }

    public static SoundEffect GetSfx(string name)
    {
        return content.Load<SoundEffect>($"{name}");
    }
}