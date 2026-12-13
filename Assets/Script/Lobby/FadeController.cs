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

    [Header("Al conectar (Host / Join)")]
    public float connectBlackHold = 0.5f;
    public float connectFadeOutDuration = 0.8f;

    private bool connectFadeDone = false;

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

        if (fadeImage != null)
        {
            fadeImage.raycastTarget = false;
        }
    }

    private void Start()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnLocalClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnLocalClientDisconnected;
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnSceneEvent += OnSceneEvent;
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnLocalClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnLocalClientDisconnected;
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnSceneEvent -= OnSceneEvent;
        }
    }

    private void OnLocalClientConnected(ulong clientId)
    {
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (clientId != NetworkManager.Singleton.LocalClientId)
        {
            return;
        }

        if (connectFadeDone)
        {
            return;
        }

        connectFadeDone = true;
        StopAllCoroutines();
        StartCoroutine(ConnectFadeRoutine());
    }

    private void OnLocalClientDisconnected(ulong clientId)
    {
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (clientId == NetworkManager.Singleton.LocalClientId)
        {
            connectFadeDone = false;
        }
    }

    private IEnumerator ConnectFadeRoutine()
    {
        SetAlpha(1f);

        yield return new WaitForSeconds(connectBlackHold);

        yield return FadeRoutine(0f, connectFadeOutDuration, null);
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
        StartCoroutine(FadeRoutine(1f, duration, onComplete));
    }

    public void FadeToClear()
    {
        StopAllCoroutines();
        StartCoroutine(FadeRoutine(0f, duration, null));
    }

    private IEnumerator FadeRoutine(float targetAlpha, float fadeDuration, Action onComplete)
    {
        Color c = fadeImage.color;
        float startAlpha = c.a;
        float t = 0f;

        if (fadeDuration <= 0f)
        {
            SetAlpha(targetAlpha);
            onComplete?.Invoke();
            yield break;
        }

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(startAlpha, targetAlpha, t / fadeDuration);
            fadeImage.color = c;
            yield return null;
        }

        c.a = targetAlpha;
        fadeImage.color = c;
        onComplete?.Invoke();
    }
}