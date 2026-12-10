using UnityEngine;

public class RhythmGameManager : MonoBehaviour {
  public RhythmGameSong Song;
  public RhythmGameSessionView TemplateSessionView;
  public PlaySong PlaySong;
  public FMODUnity.StudioEventEmitter MistakeSnapshot;
  public PlaySound MistakeSound;
  public float MistakeSoundDebounce;
  public float MistakeSnapshotDuration;

  private RhythmGameSessionView SessionView;
  private RhythmGameSession Session;

  void Start() {
    TemplateSessionView.gameObject.SetActive(false);
    StartSongSession(Song);
  }

  void Update() {
    if (Playing) {
      Session.Update();

      if (WrappedInput.GetButtonDown("Fire")) {
        Debug.Log("Restart");
        StartSongSession(Song);
      }
    }
  }

  private void StartSongSession(RhythmGameSong song) {
    if (Session != null)
      DestroySongSession();

    GameObject templateSessionViewGameObject = TemplateSessionView.gameObject;
    GameObject sessionViewGameObject = Instantiate(
      templateSessionViewGameObject,
      templateSessionViewGameObject.transform.parent
    );

    sessionViewGameObject.SetActive(true);
    SessionView = sessionViewGameObject.GetComponent<RhythmGameSessionView>();

    Session = new(
      song: song,
      view: SessionView,
      playSong: PlaySong,
      mistakeSnapshot: MistakeSnapshot,
      mistakeSound: MistakeSound,
      mistakeSoundDebounce: MistakeSoundDebounce,
      mistakeSnapshotDuration: MistakeSnapshotDuration
    );
  }

  private void DestroySongSession() {
    Session.Destroy();
    Session = null;
    Destroy(SessionView.gameObject);
  }

  private bool Playing => Session != null;
}
