using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.InputSystem;

public class SelectButtonScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler{
    private string lvlID;
    private string lvlName;
    private TMP_Text bottomText;
    private ScrollRect scroll;

    private bool clickable;
    private string lockedText;

    [SerializeField] TMP_Text buttonText;
    [SerializeField] RectTransform yellowFill;

    public void Setup(LvlNode node, TMP_Text bottomText, ScrollRect scroll)
    {
        lvlID = node.lvlID;
        lvlName = GameData.namesDict[lvlID];
        buttonText.text = lvlID;
        this.bottomText = bottomText;
        this.scroll = scroll;

        Button button = GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(OnSelected);

        bool completed = node.Completed();
        int origcomp = node.OrigCompletion();
        GetComponent<Image>().color = completed ? Color.green : Color.red;

        float origcompRatio = completed ? 0 : (node.condition > 0 ? ((float) origcomp / node.condition) : 1);
        yellowFill.sizeDelta = new Vector2(0f, origcompRatio * GetComponent<RectTransform>().rect.height);
        
        clickable = completed || origcomp >= node.condition;
        lockedText = $"Locked ({origcomp}/{node.condition})";
    }

    private void OnSelected(){
        if (Application.isEditor && Keyboard.current.vKey.isPressed){
            clickable = true; Debug.Log($"devskipped to {lvlID}");
        }
        
        if (clickable){
            GameData.lvlID = lvlID;
            GameData.scrollPos = scroll.horizontalNormalizedPosition;
            SceneManager.LoadScene("LevelScene");
        }
        else{
            bottomText.text = lockedText;
        }
    }

    public void OnPointerEnter(PointerEventData eventData){
        bottomText.text = lvlName;
    }

    public void OnPointerExit(PointerEventData eventData){
        bottomText.text = "Click to select level.";
    }
}
