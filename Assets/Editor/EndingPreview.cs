using UnityEditor;
using UnityEngine;

public static class EndingPreview
{
    [MenuItem("Утренник/Посмотреть финал/Победа")]
    static void Win() => Preview(0,false);
    [MenuItem("Утренник/Посмотреть финал/Ошибки")]
    static void Lose() => Preview(1,false);
    [MenuItem("Утренник/Посмотреть финал/Время вышло")]
    static void Timeout() => Preview(0,true);

    static void Preview(int extra,bool timeout)
    {
        var q = Object.FindAnyObjectByType<VisitQueue>();
        if (!Application.isPlaying || !q || q.InHall || q.Day == null)
        {
            Debug.Log("Нажмите Play, затем «Играть». Выберите финал во время вступления или проверки детей.");
            return;
        }
        var intro = Object.FindAnyObjectByType<OpeningSequence>();
        if (intro) intro.Finish();
        if (!timeout)
        {
            int n = Mathf.Min(6,q.hall.places.Length,q.database.profiles.Length);
            for(int i=0;i<n;i++)
            {
                var place = q.hall.places[i];
                place.sprite = q.database.profiles[i].cleanSprite;
                place.enabled = true;
            }
        }
        DayFinale.CompletedDay = q.Today;
        DayFinale.SetResult(extra==0 ? 0 : q.allowedErrors+extra,q.allowedErrors,timeout);
        q.BeginEnding();
    }
}
