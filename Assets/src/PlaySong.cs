using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlaySong : MonoBehaviour {
  private static FMOD.GUID? CurrentSongGuid = null;
  private static FMOD.Studio.EventInstance? CurrentSongEventInstance = null;

  public bool PlayOnStart = true;
  public FMODUnity.StudioEventEmitter EventEmitter;

  public FMOD.Studio.EventInstance EventInstance => EventEmitter.EventInstance;

  private FMOD.GUID EventGuid => EventEmitter.EventReference.Guid;

  void Start() {
    if (PlayOnStart) {
      Play();
    }
  }

  public void Play() {
    // If the song is already playing, nothing to do
    if (CurrentSongGuid == EventGuid)
      return;

    if (CurrentSongGuid != null) {
      Debug.LogWarning("Another song is already playing. Stopping it abruptly.");
      CurrentSongEventInstance?.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
      CurrentSongEventInstance?.release();
    }

    EventEmitter.Play();

    CurrentSongGuid = EventGuid;
    CurrentSongEventInstance = EventInstance;
  }

  public void Pause() {
    EventInstance.setPaused(true);
  }

  public void Unpause() {
    EventInstance.setPaused(false);
  }

  public bool IsStopped => State == FMOD.Studio.PLAYBACK_STATE.STOPPED;

  private FMOD.Studio.PLAYBACK_STATE State {
    get {
      EventInstance.getPlaybackState(out FMOD.Studio.PLAYBACK_STATE state);
      return state;
    }
  }

  public static void Stop() {
    CurrentSongEventInstance?.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
    CurrentSongEventInstance?.release();
    CurrentSongGuid = null;
    CurrentSongEventInstance = null;
  }
}
