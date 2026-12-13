using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class FadeController : MonoBehaviour
{
    public static FadeController Instance;

    public Image fadeImage;
    public float duration = 0.4f;
    public float delayBeforeFadeIn = 0.2f;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetAlpha(0f);
    }

    private void Start()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnSceneEvent += OnSceneEvent;
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnSceneEvent -= OnSceneEvent;
        }
    }

    private void OnSceneEvent(SceneEvent e)
    {
        if (!IsConnected())
        {
            return;
        }

        if (e.SceneEventType == SceneEventType.Load)
        {
            FadeToBlack();
        }

        if (e.SceneEventType == SceneEventType.LoadEventCompleted)
        {
            StartCoroutine(FadeInDelayed());
        }
    }

    private bool IsConnected()
    {
        return NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
    }

    private void Update()
    {
        if (!IsConnected() && fadeImage != null && fadeImage.color.a > 0f)
        {
            StopAllCoroutines();
            SetAlpha(0f);
        }
    }

    private void SetAlpha(float alpha)
    {
        if (fadeImage == null) return;

        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }

    private IEnumerator FadeInDelayed()
    {
        yield return new WaitForSeconds(delayBeforeFadeIn);
        FadeToClear();
    }

    public void FadeToBlack(Action onComplete = null)
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(1f, onComplete));
    }

    public void FadeToClear()
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(0f, null));
    }

    private IEnumerator FadeRoutine(float targetAlpha, Action onComplete)
    {
        Color c = fadeImage.color;
        float startAlpha = c.a;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            fadeImage.color = c;
            yield return null;
        }

        c.a = targetAlpha;
        fadeImage.color = c;
        onComplete?.Invoke();
    }
}