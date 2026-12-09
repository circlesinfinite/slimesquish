using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleScript : MonoBehaviour{

    [SerializeField] private TextAsset textAsset;
    [SerializeField] private GameObject resetButton;
    [SerializeField] private GameObject realResetButton;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start(){
        GameData.InitFromFile(textAsset);
        resetButton.SetActive(GameData.completed.Any());
    }

    public void PlayButtonPressed(){
        SceneManager.LoadScene("SelectScene");
    }
    public void ResetButtonPressed(){
        realResetButton.SetActive(true);
    }
    public void RealResetButtonPressed(){
        PlayerPrefs.DeleteAll();
        GameData.InitFromFile(textAsset);
        SceneManager.LoadScene("SelectScene");
    }
}
