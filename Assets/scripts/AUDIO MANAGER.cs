using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AUDIOMANAGER : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip[] songs;
    public TextMeshProUGUI songNameText;
    private int currentSongIndex = 0;
    public bool change_song=false;

    void Start()
    {
        PlaySong(0);
    }
    private void Update()
    {
        if (change_song)
        {
            PlaySong(currentSongIndex);
            change_song = false;
        }
    }
    public void PlaySong(int i)
    {
        if (i >= 0 && i < songs.Length)
        {
            audioSource.clip = songs[i];
            audioSource.Play();
            songNameText.text = songs[i].name;
        }
    }
    public void NextSong()
    {
        currentSongIndex = (currentSongIndex + 1) % songs.Length;
        PlaySong(currentSongIndex);
        change_song=true;
    }

    public void PreviousSong()
    {
        currentSongIndex = (currentSongIndex - 1 + songs.Length) % songs.Length;
        PlaySong(currentSongIndex);
        change_song=true;
    }
}
