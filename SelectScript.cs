using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class SelectScript : MonoBehaviour
{
    [SerializeField] private SelectButtonScript buttonPrefab;
    [SerializeField] private SelectLineScript linePrefab;
    [SerializeField] private RectTransform mapCont;
    [SerializeField] private TMP_Text bottomText;
    [SerializeField] private ScrollRect scrollRect;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start(){
        if(GameData.lvlState == LvlState.Won){
            GameData.Complete();
        }
        GameData.lvlState = LvlState.NotLevel;
        scrollRect.horizontalNormalizedPosition = GameData.scrollPos;
        DrawMap();
        lastHeight = mapCont.rect.height;
    }

    private float lastHeight = 0;
    // Update is called once per frame
    private void Update(){
        if(Math.Abs(mapCont.rect.height - lastHeight) > 1){
            foreach (Transform child in transform) Destroy(child.gameObject);
            DrawMap();
            lastHeight = mapCont.rect.height;
        }
    }

    private void DrawMap(){
        foreach (var kvp in GameData.nodesDict){
            string lvlID = kvp.Key;
            LvlNode node = kvp.Value;

            // Add the lines to that node
            foreach (string beginID in node.connections){
                LvlNode beginNode = GameData.nodesDict[beginID];

                SelectLineScript lineObj = Instantiate(linePrefab, mapCont);
                lineObj.Setup(beginNode.Position(mapCont), node.Position(mapCont), 1f/Math.Max(1, node.condition));

                lineObj.GetComponent<RectTransform>().SetAsFirstSibling(); // Lines go underneath
            }

            SelectButtonScript nodeObj = Instantiate(buttonPrefab, mapCont);
            nodeObj.Setup(node, bottomText, scrollRect);
            nodeObj.GetComponent<RectTransform>().anchoredPosition = node.Position(mapCont);
        }
    }
}
