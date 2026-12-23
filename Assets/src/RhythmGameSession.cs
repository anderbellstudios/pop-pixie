using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RhythmGameSession {
  /**
   * Constants and scoring algorithm modified from the source code of Friday
   * Night Funkin' and used under the following license:
   * https://github.com/FunkinCrew/Funkin/blob/24250549406207988b2718f5a05bf31e5af7629e/LICENSE.md
   */
  private const float MISS_THRESHOLD = 0.16f;
  private const float DROP_THRESHOLD = 0.08f;
  private const int MAX_NOTE_SCORE = 500;
  private const int MIN_NOTE_SCORE = 9;
  private const int MISS_NOTE_SCORE = -100;
  private const float SCORING_SLOPE = 80f;
  private const float SCORING_OFFSET = 0.05499f;
  private const float HOLD_SCORE_PER_SECOND = 250f;
  private const float DROP_SCORE_PER_SECOND = -125f;

  private static readonly (float Threshold, string Label)[] NOTE_GRADE_THRESHOLDS = {
    (0.012f, "Poppin'"),
    (0.045f, "Perfect"),
    (0.09f, "Pretty good"),
    (0.135f, "Passable"),
    (MISS_THRESHOLD, "Poor"),
  };

  public static string[] NOTE_GRADES =>
    NOTE_GRADE_THRESHOLDS
      .Select(entry => entry.Label)
      .Concat(new string[] { "Missed", "Dropped" })
      .ToArray();

  private PlaySong PlaySong;
  private FMODUnity.StudioEventEmitter MistakeSnapshot;
  private PlaySound MistakeSound;
  private RhythmGameSessionView View;
  private float MistakeSoundDebounce;
  private float MistakeSnapshotDuration;
  private Action OnRestart;
  private Action OnQuit;
  private Action<RhythmGameResults> OnFinish;

  private ButtonPressHelper ButtonPressHelper = new MultipleButtonPressHelper();
  private LinearWindow<RhythmGameNote> PressableNotesWindow;
  private Dictionary<RhythmGameNoteType, RhythmGameNote> HeldNotes = new();
  private bool Paused = false;
  private RhythmGameResults Results = new();
  private int MaxPossibleScore;
  private int FMODPreviousTimelinePositionMS = -1;
  private Stopwatch FMODTimelineLastUpdateStopwatch;
  private Stopwatch MistakeSoundDebounceStopwatch;
  private AsyncTimer.EnqueuedEvent ClearMistakeSnapshot;

  public RhythmGameSession(
    RhythmGameSong song,
    RhythmGameSessionView view,
    PlaySong playSong,
    FMODUnity.StudioEventEmitter mistakeSnapshot,
    PlaySound mistakeSound,
    float mistakeSoundDebounce,
    float mistakeSnapshotDuration,
    Action onRestart,
    Action onQuit,
    Action<RhythmGameResults> onFinish
  ) {
    View = view;
    PlaySong = playSong;
    MistakeSnapshot = mistakeSnapshot;
    MistakeSound = mistakeSound;
    MistakeSoundDebounce = mistakeSoundDebounce;
    MistakeSnapshotDuration = mistakeSnapshotDuration;
    OnRestart = onRestart;
    OnQuit = onQuit;
    OnFinish = onFinish;

    RhythmGameSongData songData = song.LoadData();
    MusicEventEmitter.EventReference = song.SongEvent;

    PressableNotesWindow = new(songData.Notes, onExitWindow: MissedNote);
    NotesView.Init(songData, getTime: () => CurrentTime);

    MaxPossibleScore = songData
      .Notes.Select(note => {
        int perfectHitScore = ScoreNoteHit(0f);
        int holdScore = (int)(note.Duration * HOLD_SCORE_PER_SECOND);
        return perfectHitScore + holdScore;
      })
      .Sum();

    UpdateScore(0f);

    PlaySong.Play();
  }

  public void Update() {
    if (Paused) {
      ButtonPressHelper.Clear();
      return;
    }

    PressableNotesWindow.Update(note =>
      note.RelativeTime(CurrentTime) <= MISS_THRESHOLD
      && note.RelativeTime(CurrentTime, end: true) >= -MISS_THRESHOLD
    );

    if (ButtonPressHelper.GetButtonPress("Pause")) {
      Pause();
    }

    if (ButtonPressHelper.GetButtonPress("Rhythm Game Left")) {
      HandleButtonDown(RhythmGameNoteType.Left);
    }

    if (ButtonPressHelper.GetButtonPress("Rhythm Game Down")) {
      HandleButtonDown(RhythmGameNoteType.Down);
    }

    if (ButtonPressHelper.GetButtonPress("Rhythm Game Up")) {
      HandleButtonDown(RhythmGameNoteType.Up);
    }

    if (ButtonPressHelper.GetButtonPress("Rhythm Game Right")) {
      HandleButtonDown(RhythmGameNoteType.Right);
    }

    if (WrappedInput.GetButtonUp("Rhythm Game Left")) {
      HandleButtonUp(RhythmGameNoteType.Left);
    }

    if (WrappedInput.GetButtonUp("Rhythm Game Down")) {
      HandleButtonUp(RhythmGameNoteType.Down);
    }

    if (WrappedInput.GetButtonUp("Rhythm Game Up")) {
      HandleButtonUp(RhythmGameNoteType.Up);
    }

    if (WrappedInput.GetButtonUp("Rhythm Game Right")) {
      HandleButtonUp(RhythmGameNoteType.Right);
    }

    if (PlaySong.IsStopped)
      OnFinish(Results);
  }

  public void Destroy() {
    PlaySong.Stop();
  }

  /**
   * Pause the song and display the pause menu. In addition, we pause the
   * timeline-smoothing stopwatch so that notes remain at the same positions
   * while the game is paused.
   */
  private void Pause() {
    PlaySong.Pause();
    View.Pause(onResume: Resume, onRestart: OnRestart, onQuit: OnQuit);
    FMODTimelineLastUpdateStopwatch.Pause();
    Paused = true;
  }

  /**
   * Resume the song. We revert FMOD's timeline position to its last recorded
   * value; if we don't do this prior to unpausing the song, the timeline
   * position jumps unpredictably. We also don't unpause the stopwatch, meaning
   * that notes remain stationary until FMOD provides an updated timeline
   * position (which recreates the stopwatch).
   */
  private void Resume() {
    MusicEventEmitter.EventInstance.setTimelinePosition(FMODPreviousTimelinePositionMS);
    PlaySong.Unpause();
    Paused = false;
  }

  private void HandleButtonDown(RhythmGameNoteType noteType) {
    /**
     * If there are multiple matching notes, return the earliest one so that
     * notes are pressed in the correct order.
     */
    RhythmGameNote note = PressableNotes.Find(note => note.Type == noteType);

    if (note == null) {
      NoteNotFound(noteType);
    } else {
      HitNote(note);
    }

    NotesView.HandleButtonDown(noteType);
  }

  private void HandleButtonUp(RhythmGameNoteType noteType) {
    if (HeldNotes.ContainsKey(noteType)) {
      ReleaseNote(HeldNotes[noteType]);
    }

    NotesView.HandleButtonUp(noteType);
  }

  private void HitNote(RhythmGameNote note) {
    PressableNotesWindow.RemoveEarly(note);
    NotesView.HitNote(note);

    if (note.IsHold) {
      HeldNotes.Add(note.Type, note);
    }

    float relativeTime = Mathf.Abs(note.RelativeTime(CurrentTime));
    UpdateScore(ScoreNoteHit(relativeTime));
    GotNoteGrade(GradeNoteHit(relativeTime));
    EnhancedDataCollection.LogIfEnabled(() =>
      $"Hit note {note.TempIndex} at {CurrentTime} with relative time {note.RelativeTime(CurrentTime)}"
    );
  }

  private void ReleaseNote(RhythmGameNote note) {
    float remainingDuration = note.RelativeTime(CurrentTime, end: true);

    bool closeEnough = remainingDuration <= DROP_THRESHOLD;
    if (closeEnough) {
      remainingDuration = 0f;
    } else {
      PlayMistakeSound();
      Results.RecordNoteGrade("Dropped");
    }

    float heldDuration = note.Duration - remainingDuration;

    HeldNotes.Remove(note.Type);
    NotesView.ReleaseNote(note, closeEnough: closeEnough);

    float holdScore = heldDuration * HOLD_SCORE_PER_SECOND;
    float dropScore = remainingDuration * DROP_SCORE_PER_SECOND;
    int scoreChange = (int)(holdScore + dropScore);
    UpdateScore(scoreChange);
  }

  private void MissedNote(RhythmGameNote note) {
    GotNoteGrade("Missed");
    UpdateScore(MISS_NOTE_SCORE);
    PlayMistakeSound();
  }

  private void NoteNotFound(RhythmGameNoteType noteType) {
    UpdateScore(MISS_NOTE_SCORE);
    Results.RecordNoteGrade("Missed");
    PlayMistakeSound();
  }

  private void PlayMistakeSound() {
    if (
      MistakeSoundDebounceStopwatch == null
      || MistakeSoundDebounceStopwatch.Time() >= MistakeSoundDebounce
    ) {
      MistakeSound.Play();
      MistakeSoundDebounceStopwatch = new Stopwatch.BaseTime();
    }

    if (ClearMistakeSnapshot == null) {
      MistakeSnapshot.Play();
    } else {
      AsyncTimer.BaseTime.ClearTimeout(ClearMistakeSnapshot);
    }

    ClearMistakeSnapshot = AsyncTimer.BaseTime.SetTimeout(
      () => {
        MistakeSnapshot.Stop();
        ClearMistakeSnapshot = null;
      },
      MistakeSnapshotDuration
    );
  }

  private int ScoreNoteHit(float relativeTime) {
    /**
     * Although most misses are handled by MissedNote, this case can arise if a
     * hold note is pressed late.
     */
    if (relativeTime > MISS_THRESHOLD)
      return MISS_NOTE_SCORE;

    /**
     * Curve that outputs a value close to 1 at relativeTime = 0 and approaches
     * 0 at approximately relativeTime = 0.15.
     */
    float factor = 1f - 1f / (1f + Mathf.Exp(-SCORING_SLOPE * (relativeTime - SCORING_OFFSET)));

    return (int)(MAX_NOTE_SCORE * factor + MIN_NOTE_SCORE);
  }

  private string GradeNoteHit(float relativeTime) {
    foreach (var (threshold, label) in NOTE_GRADE_THRESHOLDS) {
      if (relativeTime <= threshold)
        return label;
    }

    return "Missed";
  }

  private void UpdateScore(float scoreChange) {
    Results.Score = Mathf.Max(0f, Results.Score + scoreChange);
    int scoreDigits = Mathf.CeilToInt(Mathf.Log10((float)MaxPossibleScore));
    View.UpdateScore((int)Results.Score, scoreDigits);
  }

  private void GotNoteGrade(string grade) {
    Results.RecordNoteGrade(grade);
    View.ShowNoteGrade(grade);
  }

  /**
   * The timeline position reported by FMOD updates infrequently, so we smooth
   * it by tracking the time since it last changed.
   */
  private float CurrentTime {
    get {
      int timelinePositionMS = FMODTimelinePositionMS;

      if (timelinePositionMS == FMODPreviousTimelinePositionMS) {
        return FMODPreviousTimelinePositionMS / 1000f + FMODTimelineLastUpdateStopwatch.Time();
      }

      FMODPreviousTimelinePositionMS = timelinePositionMS;
      FMODTimelineLastUpdateStopwatch = new Stopwatch.BaseTime();

      return timelinePositionMS / 1000f;
    }
  }

  private int FMODTimelinePositionMS {
    get {
      MusicEventEmitter.EventInstance.getTimelinePosition(out int timelinePosition);
      return timelinePosition;
    }
  }

  private RhythmGameNotesView NotesView => View.NotesView;
  private FMODUnity.StudioEventEmitter MusicEventEmitter => PlaySong.EventEmitter;
  private List<RhythmGameNote> PressableNotes => PressableNotesWindow.Current;
}
