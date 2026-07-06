using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;

namespace Throbber.Ext;

public static class SpriteBatchExt
{
    private static Texture2D texture;

    public static Texture2D GetPixel(this SpriteBatch spriteBatch)
    {
        if (texture != null) return texture;

        texture = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
        texture.SetData([Color.White]);

        return texture;
    }

    public static void DrawRectangle(this SpriteBatch spriteBatch, Rectangle rectangle, Color color)
    {

        spriteBatch.Draw(GetPixel(spriteBatch), rectangle, color);
    }
    public static void DrawRoundedRectangleOutline(this SpriteBatch spriteBatch, Rectangle rectangle, int cornerRadius,
        Color color, int lineWidth, int sidesPerCorner = 4)
    {

        cornerRadius = Math.Clamp(cornerRadius, 0, Math.Min(rectangle.Width, rectangle.Height) / 2);
        Texture2D texture = GetPixel(spriteBatch);

        // Edges
        // Top
        spriteBatch.Draw(texture,
            new Rectangle(rectangle.X + cornerRadius, rectangle.Y, rectangle.Width - 2 * cornerRadius, lineWidth),
            color);
        // Bottom
        spriteBatch.Draw(texture,
            new Rectangle(rectangle.X + cornerRadius, rectangle.Y + rectangle.Height - lineWidth,
                rectangle.Width - 2 * cornerRadius, lineWidth), color);
        // Left
        spriteBatch.Draw(texture,
            new Rectangle(rectangle.X, rectangle.Y + cornerRadius, lineWidth, rectangle.Height - 2 * cornerRadius),
            color);
        // Right
        spriteBatch.Draw(texture,
            new Rectangle(rectangle.X + rectangle.Width - lineWidth, rectangle.Y + cornerRadius,
                lineWidth, rectangle.Height - 2 * cornerRadius), color);

        // Corners
        Vector2 topLeft = new(rectangle.X + cornerRadius, rectangle.Y + cornerRadius);
        Vector2 topRight = new(rectangle.X + rectangle.Width - cornerRadius - 1, rectangle.Y + cornerRadius);
        Vector2 bottomLeft = new(rectangle.X + cornerRadius, rectangle.Y + rectangle.Height - cornerRadius - 1);
        Vector2 bottomRight = new(rectangle.X + rectangle.Width - cornerRadius - 1,
            rectangle.Y + rectangle.Height - cornerRadius - 1);

        DrawQuarterCircle(spriteBatch, topLeft, cornerRadius, color, sidesPerCorner, MathF.PI, MathF.PI * 1.5f,
            lineWidth);
        DrawQuarterCircle(spriteBatch, topRight, cornerRadius, color, sidesPerCorner, MathF.PI * 1.5f, MathF.Tau,
            lineWidth);
        DrawQuarterCircle(spriteBatch, bottomLeft, cornerRadius, color, sidesPerCorner, MathF.PI / 2f, MathF.PI,
            lineWidth);
        DrawQuarterCircle(spriteBatch, bottomRight, cornerRadius, color, sidesPerCorner, 0, MathF.PI / 2f, lineWidth);
    }


    private static void DrawQuarterCircle(SpriteBatch spriteBatch, Vector2 center, float radius, Color color, int sides,
        float startAngle, float endAngle, int lineWidth)
    {
        Vector2 lastPoint = center + radius * new Vector2(MathF.Cos(startAngle), MathF.Sin(startAngle));
        for (int i = 1; i <= sides; i++) {
            float angle = MathHelper.Lerp(startAngle, endAngle, i / (float)sides);
            Vector2 newPoint = center + radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            spriteBatch.DrawLine(lastPoint, newPoint, color, lineWidth); // <-- Use overload that supports thickness
            lastPoint = newPoint;
        }
    }


    public static void FillRoundedRectangle(this SpriteBatch spriteBatch, Rectangle rectangle, int cornerRadius,
        Color color, int cornerSides = 8)
    {

        cornerRadius = Math.Clamp(cornerRadius, 0, Math.Min(rectangle.Width, rectangle.Height) / 2);
        Texture2D texture = GetPixel(spriteBatch);

        // Center rectangle (without corners)
        Rectangle center = new(rectangle.X + cornerRadius, rectangle.Y + cornerRadius,
            rectangle.Width - 2 * cornerRadius, rectangle.Height - 2 * cornerRadius);
        spriteBatch.Draw(texture, center, color);

        // Horizontal sides
        spriteBatch.Draw(texture, new Rectangle(center.X, rectangle.Y, center.Width, cornerRadius), color); // top
        spriteBatch.Draw(texture, new Rectangle(center.X, center.Y + center.Height, center.Width, cornerRadius),
            color); // bottom

        // Vertical sides
        spriteBatch.Draw(texture, new Rectangle(rectangle.X, center.Y, cornerRadius, center.Height), color); // left
        spriteBatch.Draw(texture, new Rectangle(center.X + center.Width, center.Y, cornerRadius, center.Height),
            color); // right

        // Fill corners as quarter circles
        FillQuarterCircle(spriteBatch, new Vector2(rectangle.X + cornerRadius, rectangle.Y + cornerRadius),
            cornerRadius, color, cornerSides, MathF.PI, MathF.PI * 1.5f); // top-left
        FillQuarterCircle(spriteBatch, new Vector2(rectangle.Right - cornerRadius - 1, rectangle.Y + cornerRadius),
            cornerRadius, color, cornerSides, MathF.PI * 1.5f, MathF.Tau); // top-right
        FillQuarterCircle(spriteBatch, new Vector2(rectangle.X + cornerRadius, rectangle.Bottom - cornerRadius - 1),
            cornerRadius, color, cornerSides, MathF.PI / 2f, MathF.PI); // bottom-left
        FillQuarterCircle(spriteBatch,
            new Vector2(rectangle.Right - cornerRadius - 1, rectangle.Bottom - cornerRadius - 1), cornerRadius, color,
            cornerSides, 0, MathF.PI / 2f); // bottom-right
    }

    private static void FillQuarterCircle(SpriteBatch spriteBatch, Vector2 center, float radius, Color color, int sides,
        float startAngle, float endAngle)
    {
        Texture2D texture = GetPixel(spriteBatch);
        Vector2 last = center;

        for (int i = 0; i < sides; i++) {
            float angle1 = MathHelper.Lerp(startAngle, endAngle, i / (float)sides);
            float angle2 = MathHelper.Lerp(startAngle, endAngle, (i + 1) / (float)sides);

            Vector2 p1 = center + new Vector2(MathF.Cos(angle1), MathF.Sin(angle1)) * radius;
            Vector2 p2 = center + new Vector2(MathF.Cos(angle2), MathF.Sin(angle2)) * radius;

            // Triangle fan: center → p1 → p2
            spriteBatch.DrawTriangle(center, p1, p2, color);
        }
    }

    public static void DrawTriangle(this SpriteBatch spriteBatch, Vector2 p1, Vector2 p2, Vector2 p3, Color color)
    {
        Vector2[] points = [p1, p2, p3];
        Array.Sort(points, (a, b) => a.Y.CompareTo(b.Y));

        var texture = GetPixel(spriteBatch);

        for (float y = points[0].Y; y <= points[2].Y; y++) {
            if (y < points[1].Y) {
                float x1 = MathHelper.Lerp(points[0].X, points[1].X,
                    (y - points[0].Y) / (points[1].Y - points[0].Y + 0.0001f));
                float x2 = MathHelper.Lerp(points[0].X, points[2].X,
                    (y - points[0].Y) / (points[2].Y - points[0].Y + 0.0001f));
                spriteBatch.Draw(texture, new Rectangle((int)Math.Min(x1, x2), (int)y, (int)Math.Abs(x2 - x1), 1),
                    color);
            } else {
                float x1 = MathHelper.Lerp(points[1].X, points[2].X,
                    (y - points[1].Y) / (points[2].Y - points[1].Y + 0.0001f));
                float x2 = MathHelper.Lerp(points[0].X, points[2].X,
                    (y - points[0].Y) / (points[2].Y - points[0].Y + 0.0001f));
                spriteBatch.Draw(texture, new Rectangle((int)Math.Min(x1, x2), (int)y, (int)Math.Abs(x2 - x1), 1),
                    color);
            }
        }
    }


    public static void DrawBorder(this SpriteBatch spriteBatch, Rectangle rectangle, Color color, int lineWidth)
    {

        Texture2D texture = GetPixel(spriteBatch);

        spriteBatch.Draw(texture, new Rectangle(rectangle.X, rectangle.Y, lineWidth, rectangle.Height + lineWidth),
            color);
        spriteBatch.Draw(texture, new Rectangle(rectangle.X, rectangle.Y, rectangle.Width + lineWidth, lineWidth),
            color);
        spriteBatch.Draw(texture,
            new Rectangle(rectangle.X + rectangle.Width, rectangle.Y, lineWidth, rectangle.Height + lineWidth), color);
        spriteBatch.Draw(texture,
            new Rectangle(rectangle.X, rectangle.Y + rectangle.Height, rectangle.Width + lineWidth, lineWidth), color);
    }

    public static void DrawLine(this SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color,
        float thickness = 1f)
    {
        Vector2 edge = end - start;
        float angle = (float)Math.Atan2(edge.Y, edge.X);
        spriteBatch.Draw(GetPixel(spriteBatch), start, null, color,
            angle, Vector2.Zero, new Vector2(edge.Length(), thickness), SpriteEffects.None, 0);
    }
    
    public static void FillCircle(this SpriteBatch spriteBatch, Vector2 center, float radius, int sides, Color color)
    {
        Texture2D pixel = GetPixel(spriteBatch);
        Vector2[] points = new Vector2[sides + 1];

        for (int i = 0; i <= sides; i++) {
            float angle = i * MathF.Tau / sides;
            points[i] = center + radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }

        for (int i = 0; i < sides; i++) {
            DrawTriangle(spriteBatch, center, points[i], points[i + 1], color);
        }
    }


    public static void DrawCircle(this SpriteBatch spriteBatch, Vector2 center, float radius, int sides, Color color)
    {
        var points = new Vector2[sides + 1];
        for (int i = 0; i <= sides; i++) {
            float angle = i * MathF.Tau / sides;
            points[i] = center + radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }

        for (int i = 0; i < sides; i++) {
            spriteBatch.DrawLine(points[i], points[i + 1], color);
        }
    }
}