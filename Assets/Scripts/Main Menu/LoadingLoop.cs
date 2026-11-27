using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LoadingLoop : MonoBehaviour
{
    private TMP_Text tmpText; 
    public string baseText = "Loading";
    public float interval = 0.5f;

    private Coroutine loadingCoroutine;

    void OnEnable()
    {
        // automatically grab the component immediately when turned on
        tmpText = GetComponent<TMP_Text>();

        // set variable to coroutine loading dot animation
        loadingCoroutine = StartCoroutine(AnimateLoading());
    }

    void OnDisable()
    {
        if (loadingCoroutine != null)
            StopCoroutine(loadingCoroutine);
    }

    IEnumerator AnimateLoading()
    {
        int dotCount = 0;
        while (true)
        {
            string dots = new string('.', dotCount);
            
            tmpText.text = baseText + dots;
            
            dotCount = (dotCount + 1) % 4; 
            yield return new WaitForSeconds(interval);
        }
    }
}
