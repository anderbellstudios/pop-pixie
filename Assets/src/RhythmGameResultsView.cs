using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class RhythmGameResultsView : MonoBehaviour {
  public GameObject TemplateGridEntry;
  public UnityEvent OnRetry;
  public UnityEvent OnContinue;

  private List<GameObject> GridEntries = new();

  void Start() {
    TemplateGridEntry.SetActive(false);
    Hide();
  }

  void Update() {
    if (WrappedInput.GetButtonDown("Reload"))
      Retry();
    if (WrappedInput.GetButtonDown("Confirm"))
      Continue();
  }

  public void Display(RhythmGameResults results) {
    foreach (string grade in RhythmGameSession.NOTE_GRADES) {
      int count = results.GetGradeCount(grade);
      CreateGridEntry(grade, count);
    }

    CreateGridEntry("Score", (int)results.Score);

    Show();
  }

  private void Show() {
    gameObject.SetActive(true);
  }

  private void Hide() {
    foreach (GameObject gridEntry in GridEntries) {
      Destroy(gridEntry);
    }

    GridEntries.Clear();

    gameObject.SetActive(false);
  }

  private void Retry() {
    Hide();
    OnRetry.Invoke();
  }

  private void Continue() {
    Hide();
    OnContinue.Invoke();
  }

  private void CreateGridEntry(string label, int value) {
    GameObject gridEntry = Instantiate(TemplateGridEntry, TemplateGridEntry.transform.parent);

    gridEntry.transform.Find("Label").GetComponent<TMP_Text>().text = label;
    gridEntry.transform.Find("Value").GetComponent<TMP_Text>().text = value.ToString();

    gridEntry.SetActive(true);

    GridEntries.Add(gridEntry);
  }
}
