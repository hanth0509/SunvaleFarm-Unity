using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GraphicsManager : MonoBehaviour
{
    public Button[] buttons;

    public void OnButtonClick(Button clickedButton)
    {
        foreach (Button btn in buttons)
        {
            if (btn == clickedButton)
            {
                Transform firstChild = btn.transform.GetChild(0);  
                firstChild.gameObject.SetActive(true);             
                switch (btn.gameObject.name.ToLower())
                {
                    case "low":
                        QualitySettings.SetQualityLevel(0);
                        Debug.Log("Graphics set to Low");
                        break;
                    case "middle":
                        QualitySettings.SetQualityLevel(1);
                        Debug.Log("Graphics set to Middle");
                        break;
                    case "high":
                        QualitySettings.SetQualityLevel(2);
                        Debug.Log("Graphics set to High");
                        break;
                    default:
                        Debug.LogWarning("Invalid quality level!");
                        break;
                }
            }
            else
            {
                Transform firstChild = btn.transform.GetChild(0);    
                firstChild.gameObject.SetActive(false);    
            }
        }
    }
}
