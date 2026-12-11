using UnityEngine;

public class RhythmGameManager : MonoBehaviour {
  public RhythmGameSessionView TemplateSessionView;
  public PlaySong PlaySong;
  public FMODUnity.StudioEventEmitter MistakeSnapshot;
  public PlaySound MistakeSound;
  public float MistakeSoundDebounce;
  public float MistakeSnapshotDuration;
  public AMenu MainMenu;

  private RhythmGameSong Song;
  private RhythmGameSessionView SessionView;
  private RhythmGameSession Session;

  void Start() {
    TemplateSessionView.gameObject.SetActive(false);
  }

  void Update() {
    if (Playing)
      Session.Update();
  }

  public void StartSongSession(RhythmGameSong song) {
    MainMenu.Close();

    if (Session != null)
      DestroySongSession();

    Song = song;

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
      mistakeSnapshotDuration: MistakeSnapshotDuration,
      onRestart: RestartSong,
      onQuit: QuitSong
    );
  }

  private void RestartSong() {
    StartSongSession(Song);
  }

  private void QuitSong() {
    DestroySongSession();
    MainMenu.Open();
  }

  private void DestroySongSession() {
    Session.Destroy();
    Session = null;
    Song = null;
    Destroy(SessionView.gameObject);
  }

  private bool Playing => Session != null;
}
