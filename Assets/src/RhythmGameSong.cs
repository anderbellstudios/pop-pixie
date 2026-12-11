using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/RhythmGameSong")]
[System.Serializable]
public class RhythmGameSong : ScriptableObject {
  /** The name of a file in /Assets/StreamingAssets/Rhythm Game Data */
  public string MIDIFileName = "Example.mid";
  public int MIDITrackIndex = 0;
  public FMODUnity.EventReference SongEvent;

  public RhythmGameSongData LoadData() {
    return RhythmGameSongParser.ParseMidi(
      System.IO.Path.Combine(Application.streamingAssetsPath, "Rhythm Game Data", MIDIFileName),
      trackIndex: MIDITrackIndex
    );
  }
}
