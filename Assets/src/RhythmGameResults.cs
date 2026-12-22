using System.Collections;
using System.Collections.Generic;

public class RhythmGameResults {
  public Dictionary<string, int> NoteCountsByGrade = new();
  public float Score = 0f;

  public int GetGradeCount(string grade) {
    NoteCountsByGrade.TryGetValue(grade, out int count);
    return count;
  }

  public void RecordNoteGrade(string grade) {
    NoteCountsByGrade[grade] = GetGradeCount(grade) + 1;
  }
}
