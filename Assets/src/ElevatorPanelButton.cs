using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ElevatorPanelButton : MonoBehaviour {
  public string Level;
  public int LevelIndex = -1;
  public int SkipAfterLevelIndex = -1;
  public Color AccessibleColor;
  public Color AccessibleSelectedColor;
  public Color InaccessibleColor;
  public Color InaccessibleSelectedColor;
  public Color NextColor;
  public Color NextSelectedColor;
  public Image MetalImage;
  public Image CrossImage;
  public Oscillate OscillateSize;
  public OscillateBrightness OscillateOutline;
  public OscillateOpacity OscillateGlow;
  public ElevatorEvents ElevatorEvents;
  public UnityEvent OnInaccessible;
  public UnityEvent OnSkipped;
  public UnityEvent TemporaryOnNoPreviousLevels;

  private bool Accessible;
  private bool Skipped;
  private bool Next;

  void Start() {
    bool playable = LevelIndex > -1;
    bool skippable = SkipAfterLevelIndex > -1;

    if (playable == skippable) {
      Debug.LogError("All floors must be playable XOR skippable");
    }

    int nextLevelIndex = LevelCompletionData.LevelCompleted + 1;
    Accessible = playable && LevelIndex <= nextLevelIndex;
    Skipped = skippable && SkipAfterLevelIndex < nextLevelIndex;
    Next = LevelIndex == nextLevelIndex;

    UpdateState();
    SelectionChangeListener.AddListener((current, previous) => UpdateState(), gameObject);
  }

  public void Activate() {
    if (Next) {
      ElevatorEvents.PickLevel(Level);
    } else if (Accessible) {
      TemporaryOnNoPreviousLevels.Invoke();
    } else if (Skipped) {
      OnSkipped.Invoke();
    } else {
      OnInaccessible.Invoke();
    }
  }

  private void UpdateState() {
    bool selected = EventSystem.current.currentSelectedGameObject == gameObject;

    float metalBrightness = Accessible ? 1f : 0.85f;
    MetalImage.color = new Color(metalBrightness, metalBrightness, metalBrightness, 1f);

    CrossImage.enabled = Skipped;

    bool glowEnabled = !selected && Accessible;
    OscillateOutline.enabled = glowEnabled;
    OscillateGlow.enabled = glowEnabled;
    OscillateSize.enabled = selected;

    Color color = OutlineColor(selected);
    OscillateOutline.SetColor(color);
    OscillateGlow.SetColor(glowEnabled ? color : Color.clear);
  }

  private Color OutlineColor(bool selected) {
    if (Next)
      return selected ? NextSelectedColor : NextColor;

    if (Accessible)
      return selected ? AccessibleSelectedColor : AccessibleColor;

    return selected ? InaccessibleSelectedColor : InaccessibleColor;
  }
}
