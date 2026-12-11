using System;
using TMPro;
using UnityEngine;

public class RhythmGameSessionView : MonoBehaviour {
  public RhythmGameNotesView NotesView;
  public AMenu PauseMenu;
  public TMP_Text ScoreText;
  public TMP_Text NoteGradeText;

  private Action OnResume,
    OnRestart,
    OnQuit;

  public void UpdateScore(int score, int scoreDigits) {
    ScoreText.text = score.ToString().PadLeft(scoreDigits, '0');
  }

  public void ShowNoteGrade(string grade) {
    NoteGradeText.text = grade;
  }

  public void Pause(Action onResume, Action onRestart, Action onQuit) {
    OnResume = onResume;
    OnRestart = onRestart;
    OnQuit = onQuit;
    PauseMenu.Open();
  }

  public void Resume() {
    OnResume();
  }

  public void Restart() {
    OnRestart();
  }

  public void Quit() {
    OnQuit();
  }
}
