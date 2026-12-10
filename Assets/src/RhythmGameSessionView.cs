using TMPro;
using UnityEngine;

public class RhythmGameSessionView : MonoBehaviour {
  public RhythmGameNotesView NotesView;
  public TMP_Text ScoreText;
  public TMP_Text NoteGradeText;

  public void UpdateScore(int score, int scoreDigits) {
    ScoreText.text = score.ToString().PadLeft(scoreDigits, '0');
  }

  public void ShowNoteGrade(string grade) {
    NoteGradeText.text = grade;
  }
}
