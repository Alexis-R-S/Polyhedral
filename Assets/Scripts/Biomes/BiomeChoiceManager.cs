using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

public sealed class BiomeChoiceManager : MonoBehaviour
{
    // Singleton pattern
    public static BiomeChoiceManager Instance = null;

    [SerializeField] private int TopN = 5;
    [SerializeField] private float Temperature = 0.5f;

    private Dictionary<string, BiomeRule> biomeRules;
    private System.Random random;

    private const string BiomesFormulasJsonResource = @"BiomeData/BiomeFormulas";

    void Start()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        Instance = this;
        random = new System.Random();
        LoadFormulas();
    }

    /// <summary>
    /// Change the biome based on biome rules
    /// </summary>
    /// <param name="conditions">Conditions to evaluate the scores on</param>
    /// <param name="topN">Top N biomes to select for random choice</param>
    /// <param name="temperature">Temperature to use for softmax random choice</param>
    /// <returns>Identifier of the new biome</returns>
    public string ChangeBiome(EnvironmentalConditions conditions, int topN, float temperature)
    {
        (string[] topBiomes, float[] topScores) = GetTopNBiomes(conditions, topN);

        var maxScore = topScores.Max();
        var weights = topScores.Select(score => Mathf.Exp(score - maxScore)/temperature).ToArray();
        var randomValue = random.NextDouble() * weights.Sum();

        // Choose the biome corresponding to the random value
        for (int i=0; i<topN; i++)
        {
            randomValue -= weights[i];
            if (randomValue <= 0) return topBiomes[i];
        }

        return topBiomes[^1];
    }

    /// <summary>
    /// Change the biome based on biome rules. Use default TopN and Temperature
    /// </summary>
    /// <param name="conditions">Conditions to evaluate the scores on</param>
    /// <returns>Identifier of the new biome</returns>
    public string ChangeBiome(EnvironmentalConditions conditions)
    {
        return ChangeBiome(conditions, TopN, Temperature);
    }

    /// <summary>
    /// Get the N top ranking biomes: biome identifier => biome score
    /// </summary>
    private (string[], float[]) GetTopNBiomes(EnvironmentalConditions conditions, int n)
    {
        var topKvpBiomes = biomeRules.Select(kvp => new KeyValuePair<string, float>(kvp.Key, kvp.Value.EvaluateScore(conditions)))
            .OrderBy(kvp => kvp.Value)
            .Take(n);

        return (
            topKvpBiomes.Select(kvp=>kvp.Key).ToArray(),
            topKvpBiomes.Select(kvp=>kvp.Value).ToArray()
        );
    }

    private BiomeRule GetBiomeRule(string biomeIdentifier)
    {
        if (biomeRules.TryGetValue(biomeIdentifier, out BiomeRule biomeRule))
        {
            return biomeRule;
        }
        throw new ArgumentException($"Unrecognized biome identifier {biomeIdentifier}");
    }

    private void LoadFormulas()
    {
        // Build dictionary biomeRule
        biomeRules = new Dictionary<string, BiomeRule>();
        string jsonRules = ((TextAsset) Resources.Load(BiomesFormulasJsonResource))?.text;
        if (jsonRules is null)
        {
            Debug.LogError($"Cannot find resource file {BiomesFormulasJsonResource}");
            return;
        }

        var formulasJson = JsonConvert.DeserializeObject<List<BiomeFormulaJson>>(jsonRules);
        foreach (var formulaJson in formulasJson)
        {
            biomeRules.Add(
                formulaJson.Identifier,
                new BiomeRule(formulaJson.Preconditions, formulaJson.Score)
            );
        }
    }

    private class BiomeFormulaJson
    {
        [JsonProperty("identifier")]
        public string Identifier;

        [JsonProperty("score")]
        public string Score;

        [JsonProperty("preconditions")]
        public string[] Preconditions;
    }
}
