using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuMusicButtonUI : MonoBehaviour
{
    int cristalCost;
    private void Start()
    {
        if (name.StartsWith("reklamButton-", System.StringComparison.Ordinal))
        {
            gameObject.SetActive(false);
            return;
        }
        GetComponent<Button>().onClick.AddListener(Button);
    }

    public void SetCristalCost(int value)
    {
        cristalCost = value;
    }

    public void Button()
    {
        SoundFeedback.Instance?.PlayUIClick();
        string[] names = name.Split('-'); // index 1 is id
        int id = int.Parse(names[1]);
        

        if (names[0] == "cristalButton")
        {
            Transform musicPanel = transform.parent.parent.parent;
            Menu.instance.CristalButton(id,cristalCost,musicPanel);
        }            
        else if (names[0] == "playButton")
            Menu.instance.PlayButton(id);
    }
}
