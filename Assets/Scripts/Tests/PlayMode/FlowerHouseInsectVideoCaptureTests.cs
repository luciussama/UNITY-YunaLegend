using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Grava quadros da FlowerHouse com o piloto QA (autoplay) para a previa MP4
// da fuga dos insetinhos (Rodada B, 2026-12-20). Camera da propria fase.
public sealed class FlowerHouseInsectVideoCaptureTests
{
    [UnityTest]
    public IEnumerator RecordInsectFleeFrames()
    {
        string outDir = "/tmp/fh-insect-frames";
        Directory.CreateDirectory(outDir);
        foreach (string old in Directory.GetFiles(outDir, "*.png"))
        {
            File.Delete(old);
        }

        // O WebQaRuntime le YUNA_QA_URL na primeira leitura (lazy), feita pelo
        // HerdingPhaseManager ao carregar a cena — sem referencia direta aqui.
        Environment.SetEnvironmentVariable("YUNA_QA_URL", "https://qa.local/?qa=1&qa_autoplay=1");

        yield return SceneManager.LoadSceneAsync("FlowerHouse_Gameplay", LoadSceneMode.Single);
        for (int i = 0; i < 30; i++)
        {
            yield return null;
        }

        Camera cam = Camera.main;
        Assert.That(cam, Is.Not.Null);

        const int width = 960;
        const int height = 540;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

        // ~150 s de jogo a 20 fps de captura (fase expandida com jardim).
        int frame = 0;
        float elapsed = 0f;
        float nextCapture = 0f;
        while (elapsed < 200f)
        {
            yield return null;
            elapsed += Time.deltaTime;
            if (elapsed < nextCapture)
            {
                continue;
            }

            nextCapture = elapsed + 0.05f;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, $"frame-{frame:D4}.png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            frame++;
        }

        Debug.Log($"[probe] insect video frames={frame}");
        UnityEngine.Object.Destroy(tex);
        UnityEngine.Object.Destroy(rt);
    }
}
