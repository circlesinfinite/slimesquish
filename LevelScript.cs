using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class LevelScript : MonoBehaviour, IPointerClickHandler{
    // Objects
    [SerializeField] private TMP_Text bottomText;
    [SerializeField] private Image lvlStateImage;
    // Assets

    [SerializeField] private Sprite[] tileSprites;
    [SerializeField] private Sprite[] lvlStateSprites;

    private RectTransform levelCont;
    private Level currLevel;
    private Vector2? measurePoint;
    private string measurements;
    private Stack<Level> history = new Stack<Level>();

    private static readonly Dictionary<Key, Vector2Int> moveDict = new(){
        {Key.W, Vector2Int.up}, {Key.UpArrow, Vector2Int.up},
        {Key.A, Vector2Int.left}, {Key.LeftArrow, Vector2Int.left},
        {Key.S, Vector2Int.down}, {Key.DownArrow, Vector2Int.down},
        {Key.D, Vector2Int.right}, {Key.RightArrow, Vector2Int.right}
    };
    private static readonly Dictionary<LvlState, int> lvlStateDict =
        new(){{LvlState.Won, 0}, {LvlState.Lost, 1}, {LvlState.Overflow, 2}};

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start(){
        levelCont = GetComponent<RectTransform>();
        LoadLevel();
    }

    // Update is called once per frame
    void Update(){
        // keys
        if (Keyboard.current.qKey.wasPressedThisFrame){
            SceneManager.LoadScene("SelectScene");
        }
        if (Keyboard.current.rKey.wasPressedThisFrame){
            LoadLevel(); UpdateText(); measurePoint = null;
        }
        if (Keyboard.current.zKey.wasPressedThisFrame){
            UpdateText(); measurePoint = null;
            if(history.Count > 0){
                currLevel = history.Pop();
                GameData.lvlState = LvlState.Normal;
            }else UpdateText("There are no previous steps to undo.");
        }
        if (GameData.lvlState == LvlState.Normal){
            try{
                foreach (var kvp in moveDict) if (Keyboard.current[kvp.Key].wasPressedThisFrame){
                    history.Push(new Level(currLevel));
                    currLevel.Move(kvp.Value);
                    string info = currLevel.Floor();
                    UpdateText();
                    if (info.Length > 0) UpdateText(info);
                    measurePoint = null;
                }
                // Draw level
                for (int i = levelCont.childCount - 1; i >= 0; i--){
                    Destroy(levelCont.GetChild(i).gameObject);
                }
                currLevel.Draw(levelCont, tileSprites);
                if (measurePoint is not null){
                    currLevel.Measure(levelCont, (Vector2) measurePoint, Vector2Int.right);
                    currLevel.Measure(levelCont, (Vector2) measurePoint, Vector2Int.up);
                }
            }
            catch (OverflowException){
                GameData.lvlState = LvlState.Overflow;
            }
            if (lvlStateImage.gameObject.activeSelf) lvlStateImage.gameObject.SetActive(false);
        }
        else{
            lvlStateImage.sprite = lvlStateSprites[lvlStateDict[GameData.lvlState]];
            if (!lvlStateImage.gameObject.activeSelf) lvlStateImage.gameObject.SetActive(true);
        }
    }

    private void LoadLevel(){
        currLevel = new (GameData.levelsDict[GameData.lvlID]);

        history.Clear();
        GameData.lvlState = LvlState.Normal;
        UpdateText();
    }

    private void UpdateText(){
        bottomText.text = GameData.namesDict[GameData.lvlID];
    }
    private void UpdateText(string str){
        bottomText.text = GameData.namesDict[GameData.lvlID] + "\n" + str;
    }

    public void OnPointerClick(PointerEventData eventData){
        Vector2 point;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            levelCont,
            eventData.position,
            eventData.pressEventCamera,
            out point
        );

        measurePoint = point;
        measurements =
            $"Horizontal measurement: {currLevel.Measure(levelCont, (Vector2) measurePoint, Vector2Int.right).Mixed()}\n" +
            $"Vertical measurement: {currLevel.Measure(levelCont, (Vector2) measurePoint, Vector2Int.up).Mixed()}";
        
        UpdateText(measurements);
    }
}

