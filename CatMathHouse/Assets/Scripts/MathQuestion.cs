using System.Collections.Generic;

public class MathQuestion
{
    public string text;
    public int answer;
    public int[] choices = new int[4];
    public int correctIndex;

    // level 0 = บวก/ลบ, 1 = คูณ, 2 = หาร, 3 = คูณแล้วบวก/ลบ
    public static MathQuestion Create(int level)
    {
        MathQuestion q = new MathQuestion();
        int a, b, c;

        if (level == 0)
        {
            a = UnityEngine.Random.Range(1, 11);
            b = UnityEngine.Random.Range(1, 11);
            if (UnityEngine.Random.Range(0, 2) == 0)
            {
                q.answer = a + b;
                q.text = a + " + " + b + " = ?";
            }
            else
            {
                if (a < b) { int temp = a; a = b; b = temp; }
                q.answer = a - b;
                q.text = a + " - " + b + " = ?";
            }
        }
        else if (level == 1)
        {
            a = UnityEngine.Random.Range(2, 10);
            b = UnityEngine.Random.Range(2, 10);
            q.answer = a * b;
            q.text = a + " × " + b + " = ?";
        }
        else if (level == 2)
        {
            b = UnityEngine.Random.Range(2, 10);
            q.answer = UnityEngine.Random.Range(2, 10);
            a = b * q.answer;
            q.text = a + " ÷ " + b + " = ?";
        }
        else
        {
            a = UnityEngine.Random.Range(2, 10);
            b = UnityEngine.Random.Range(2, 10);
            c = UnityEngine.Random.Range(1, 10);
            if (c >= a * b) c = 1; // กันคำตอบติดลบ
            if (UnityEngine.Random.Range(0, 2) == 0)
            {
                q.answer = a * b + c;
                q.text = a + " × " + b + " + " + c + " = ?";
            }
            else
            {
                q.answer = a * b - c;
                q.text = a + " × " + b + " - " + c + " = ?";
            }
        }

        q.MakeChoices();
        return q;
    }

    void MakeChoices()
    {
        // ใช้ HashSet กันไม่ให้ตัวเลือกซ้ำกัน
        HashSet<int> used = new HashSet<int>();
        used.Add(answer);
        List<int> list = new List<int>();
        list.Add(answer);

        while (list.Count < 4)
        {
            int wrong = answer + UnityEngine.Random.Range(-6, 7);
            if (wrong >= 0 && !used.Contains(wrong))
            {
                used.Add(wrong);
                list.Add(wrong);
            }
        }

        // สลับตำแหน่งคำตอบ (Fisher-Yates shuffle)
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }

        for (int i = 0; i < 4; i++)
        {
            choices[i] = list[i];
            if (list[i] == answer) correctIndex = i;
        }
    }
}
