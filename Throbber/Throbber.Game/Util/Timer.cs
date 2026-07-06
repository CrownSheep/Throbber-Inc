using System;
using Microsoft.Xna.Framework;

namespace Snake.Util;

public class Timer
{
    private float duration;
    private float remainingTime;

    private bool paused;
    private bool loop;

    public event EventHandler FinishEvent;

    public Timer(float duration, bool loop)
    {
        this.duration = duration;
        remainingTime = this.duration;
        this.loop = loop;
        paused = !loop;
    }

    public void SetDuration(float duration)
    {
        this.duration = duration;
    }

    public void SetPaused(bool paused)
    {
        this.paused = paused;
    }

    public float GetRemainingTime()
    {
        return remainingTime;
    }

    public bool Finished()
    {
        return remainingTime <= 0;
    }

    public void End()
    {
        remainingTime = 0;
    }

    public void Reset()
    {
        remainingTime = duration;
    }

    public void Tick(GameTime gameTime)
    {
        float timer = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (!paused && remainingTime >= -1)
            remainingTime -= timer;

        if (remainingTime <= 0)
        {
            OnFinishEvent();
            if (loop)
            {
                remainingTime = duration;
            }
            else
            {
                paused = true;
            }
        }
    }

    protected virtual void OnFinishEvent()
    {
        EventHandler handler = FinishEvent;
        handler?.Invoke(this, EventArgs.Empty);
    }
}