using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    public AudioClip homeMusic;
    public AudioClip gameMusic;

    [Tooltip("Scene that plays Home Music.")]
    public string homeSceneName = "MainMenu";
    [Tooltip("Scene that plays Game Music.")]
    public string gameSceneName = "Demo";

    private AudioSource audioSource;

    private string lastSceneName = "";

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            if (!TryGetComponent(out audioSource)) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.loop = true;
            audioSource.playOnAwake = false;
            audioSource.volume = 1.0f;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnDestroy()
    {
        if (instance != this) return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    void Start()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayMusic(SceneManager.GetActiveScene().name);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusic(scene.name);
    }

    public void PlayMusic(string sceneName)
    {


        AudioClip clipToPlay = null;

        if (sceneName == homeSceneName)
            clipToPlay = homeMusic;
        else if (sceneName == gameSceneName)
            clipToPlay = gameMusic;


        if (clipToPlay != null && (audioSource.clip != clipToPlay || !audioSource.isPlaying || sceneName == lastSceneName))
        {
            audioSource.clip = clipToPlay;
            audioSource.Stop();
            audioSource.Play();
        }

        lastSceneName = sceneName;
    }

    public void SetVolume(float volume)
    {
        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }


    public void RestartMusic()
    {
        if (audioSource != null && audioSource.clip != null)
        {
            audioSource.Stop();
            audioSource.Play();
        }
    }
}
