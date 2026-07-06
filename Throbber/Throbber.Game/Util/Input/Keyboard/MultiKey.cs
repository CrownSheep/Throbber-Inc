using Microsoft.Xna.Framework.Input;

namespace Snake.Util.Input.Keyboard;

public record MultiKey(params Keys[] Keys);