using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    public AudioClip sonidoClic;

    public void LoadLobbyScene()
    {
        ReproducirSonido();
        Invoke("CargarLobby", 0.7f);
    }

    void CargarLobby()
    {
        SceneManager.LoadScene("Lobby");
    }

    public void QuitGame()
    {
        ReproducirSonido();
        // Espera 2 segundos y luego cierra
        Invoke("CerrarJuego", 0.7f);
    }

    void CerrarJuego()
    {
        Application.Quit();
    }

    void ReproducirSonido()
    {
        if (sonidoClic != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio != null)
            {
                audio.PlayOneShot(sonidoClic);
            }
        }
    }
}