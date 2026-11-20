using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class BiomeFormulaManager : MonoBehaviour
{
    // Singleton pattern
    public static BiomeFormulaManager Instance = null;
    private Dictionary<string, BiomeRule> biomeRules;

    private const string BiomesFormulasJsonResource = @"BiomeData/BiomeFormulas";

    void Start()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        Instance = this;
        LoadFormulas();
    }

    public BiomeRule GetBiomeRule(string biomeIdentifier)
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
