using System;
using UnityEngine;
using UnityEngine.UI;

public class ModelSelector : MonoBehaviour
{
    public GameObject[] models;
    public Button[] buttons;
    public event Action<int> SelectionChanged;
    public Func<int, bool> SelectionFilter { get; set; }

    private int selectedCharacterIndex;

    public int SelectedCharacterIndex
    {
        get { return selectedCharacterIndex; }
    }

    private void Awake()
    {
        if (buttons != null)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                int index = i;
                PrepareButton(buttons[i]);
                buttons[i].onClick.AddListener(delegate { SelectCharacter(index); });
            }
        }

        UpdateCharacterDisplay();
    }

    public void SelectCharacter(int index)
    {
        if (models == null || models.Length == 0) return;
        int clampedIndex = Mathf.Clamp(index, 0, models.Length - 1);
        if (SelectionFilter != null && !SelectionFilter(clampedIndex)) return;

        selectedCharacterIndex = clampedIndex;
        UpdateCharacterDisplay();
        SelectionChanged?.Invoke(selectedCharacterIndex);
    }

    public void AddChoice(GameObject model, Button button)
    {
        if (model == null || button == null) return;

        int index = models != null ? models.Length : 0;
        System.Array.Resize(ref models, index + 1);
        System.Array.Resize(ref buttons, index + 1);
        models[index] = model;
        buttons[index] = button;

        PrepareButton(button);
        button.onClick.AddListener(delegate { SelectCharacter(index); });
        UpdateCharacterDisplay();
    }

    private static void PrepareButton(Button button)
    {
        button.interactable = true;

        Transform[] children = button.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child.name == "LockedImage") child.gameObject.SetActive(false);
        }

        Image[] images = button.GetComponentsInChildren<Image>(true);
        foreach (Image image in images)
        {
            if (image.gameObject != button.gameObject) image.raycastTarget = false;
        }
    }

    private void UpdateCharacterDisplay()
    {
        if (models == null || models.Length == 0) return;
        selectedCharacterIndex = Mathf.Clamp(selectedCharacterIndex, 0, models.Length - 1);

        for (int i = 0; i < models.Length; i++)
        {
            if (models[i] != null)
                models[i].SetActive(i == selectedCharacterIndex);
        }

        if (buttons == null) return;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            PrepareButton(buttons[i]);
            ColorBlock colors = buttons[i].colors;
            colors.normalColor = i == selectedCharacterIndex
                ? new Color(0.45f, 1f, 0.7f, 1f)
                : Color.white;
            colors.selectedColor = colors.normalColor;
            buttons[i].colors = colors;
        }
    }
}
