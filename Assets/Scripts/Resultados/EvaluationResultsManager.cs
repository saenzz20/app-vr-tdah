using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

#region MODELOS CLÍNICOS

[Serializable]
public class PhaseMetrics
{
    public string phaseName;
    public float tiempoTotal;
    public int aciertos;
    public int errores;
    public int intentos;
    public int erroresImpulsivos;

    public float TiempoPromedio()
    {
        return intentos > 0 ? tiempoTotal / intentos : 0f;
    }
}

[Serializable]
public class GlobalResults
{
    public float totalTime;
    public int totalAttempts;
    public int totalCorrect;
    public int totalErrors;
    public int totalImpulsiveErrors;

    public float accuracyRate;
    public float impulsivityRate;
    public float meanResponseTime;
}

[Serializable]
public class Metadata
{
    public string evaluationId;
    public string date;
    public string systemVersion;
    public string environment;
}

[Serializable]
public class Participant
{
    public string participantId;
    public int age;
    public string gender;
}

[Serializable]
public class InterpretativeIndicators
{
    public string attentionLevel;
    public string impulsivityLevel;
    public string processingSpeed;
}

[Serializable]
public class ClinicalReport
{
    public Metadata metadata;
    public Participant participant;
    public GlobalResults globalResults;
    public List<PhaseMetrics> phaseResults;
    public InterpretativeIndicators indicators;
    public string clinicalNote;
}

#endregion

public class EvaluationResultsManager : MonoBehaviour
{
    public static EvaluationResultsManager Instance;

    [Header("Resultados por fase")]
    public List<PhaseMetrics> fases = new List<PhaseMetrics>();

    private string startTimeISO;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        startTimeISO = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
    }

    // ===================== REGISTRO DE FASES =====================

    public void StartPhase(string phaseName)
    {
        if (GetPhase(phaseName) == null)
        {
            fases.Add(new PhaseMetrics
            {
                phaseName = phaseName,
                tiempoTotal = 0,
                aciertos = 0,
                errores = 0,
                intentos = 0,
                erroresImpulsivos = 0
            });
        }
    }

    public void EndPhase(string phaseName, float tiempoTotal)
    {
        var p = GetPhase(phaseName);
        if (p != null)
            p.tiempoTotal = tiempoTotal;
    }

    public void RegisterAttempt(string phaseName, bool correcto, bool impulsivo = false)
    {
        var p = GetPhase(phaseName);
        if (p == null) return;

        p.intentos++;

        if (correcto) p.aciertos++;
        else p.errores++;

        if (impulsivo) p.erroresImpulsivos++;
    }

    // ===================== REPORTE CLÍNICO FINAL =====================

    public void GenerateFinalClinicalReport()
    {
        ClinicalReport report = new ClinicalReport();

        report.metadata = new Metadata
        {
            evaluationId = $"TDAH-VR-{startTimeISO}",
            date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
            systemVersion = "VR-TDAH v1.0",
            environment = "Oculus Meta Quest"
        };

        report.participant = new Participant
        {
            participantId = "NINO_001",
            age = 8,
            gender = "M"
        };

        report.phaseResults = fases;
        report.globalResults = CalculateGlobalResults();
        report.indicators = GenerateIndicators(report.globalResults);

        report.clinicalNote =
            "Este reporte no constituye un diagnóstico clínico. " +
            "Los resultados deben ser interpretados por un profesional en psicología.";

        ExportClinicalJSON(report);
    }

    // ===================== CÁLCULOS =====================

    GlobalResults CalculateGlobalResults()
    {
        GlobalResults g = new GlobalResults();

        foreach (var p in fases)
        {
            g.totalTime += p.tiempoTotal;
            g.totalAttempts += p.intentos;
            g.totalCorrect += p.aciertos;
            g.totalErrors += p.errores;
            g.totalImpulsiveErrors += p.erroresImpulsivos;
        }

        g.accuracyRate = g.totalAttempts > 0 ?
            (float)g.totalCorrect / g.totalAttempts : 0f;

        g.impulsivityRate = g.totalErrors > 0 ?
            (float)g.totalImpulsiveErrors / g.totalErrors : 0f;

        g.meanResponseTime = g.totalAttempts > 0 ?
            g.totalTime / g.totalAttempts : 0f;

        return g;
    }

    InterpretativeIndicators GenerateIndicators(GlobalResults g)
    {
        return new InterpretativeIndicators
        {
            attentionLevel = g.accuracyRate >= 0.75 ? "Alta" :
                             g.accuracyRate >= 0.5 ? "Media" : "Baja",

            impulsivityLevel = g.impulsivityRate >= 0.5 ? "Alta" :
                               g.impulsivityRate >= 0.3 ? "Media" : "Baja",

            processingSpeed = g.meanResponseTime <= 8 ? "Alta" :
                              g.meanResponseTime <= 14 ? "Media" : "Baja"
        };
    }

    // ===================== EXPORTACIÓN =====================

    void ExportClinicalJSON(ClinicalReport report)
    {
        string json = JsonUtility.ToJson(report, true);

        string desktopPath =
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        string filePath = Path.Combine(
            desktopPath,
            $"Clinical_Report_TDAH_VR_{startTimeISO}.json"
        );

        File.WriteAllText(filePath, json);

        Debug.Log($"?? Reporte clínico generado correctamente en:\n{filePath}");
    }

    // ===================== UTILS =====================

    PhaseMetrics GetPhase(string name)
    {
        return fases.Find(p => p.phaseName == name);
    }
}
