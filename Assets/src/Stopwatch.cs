using UnityEngine;

public abstract class Stopwatch {
  protected abstract float CurrentTime();

  public class BaseTime : Stopwatch {
    protected override float CurrentTime() => UnityEngine.Time.time;
  }

  public class PlayingTime : Stopwatch {
    protected override float CurrentTime() => global::PlayingTime.time;
  }

  private float StartTime,
    RelativePausedAt;
  private bool Paused = false;

  public Stopwatch() {
    Reset();
  }

  public void Reset() {
    StartTime = CurrentTime();
    Paused = false;
  }

  public void Pause() {
    RelativePausedAt = Time();
    Paused = true;
  }

  public void Unpause() {
    if (Paused) {
      StartTime = CurrentTime() - RelativePausedAt;
      Paused = false;
    }
  }

  public float Time() {
    if (Paused) {
      return RelativePausedAt;
    } else {
      return CurrentTime() - StartTime;
    }
  }

  public float UnclampedProgress(float duration) => Time() / duration;

  public float LoopedProgress(float duration) => UnclampedProgress(duration) % 1f;

  public float Progress(float duration) => Mathf.Clamp01(UnclampedProgress(duration));
}
