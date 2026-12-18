using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using MonoMod.RuntimeDetour;
using UnityEngine;
using Newtonsoft.Json.Linq;

using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

// Use the below namespaces if you want to use CUCoreLib features. You can remove them if you don't need them.
using CUCoreLib.ContentReload;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using CUCoreLib.Saving;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Drawing.Text;


namespace ModNamespace
{
    [BepInPlugin(ModGUID, ModName, ModVersion)]
    [BepInDependency("net.cucorelib", BepInDependency.DependencyFlags.HardDependency)] 
    public class Plugin : BaseUnityPlugin
    {
        public const string ModGUID = "com.Doppler.lanterns";
        public const string ModName = "Doppler's Expanded Lanterns";
        public const string ModVersion = "1.0.0";

        internal static new ManualLogSource Logger;
        private readonly Harmony _harmony = new(ModGUID);
        public static Plugin Instance { get; private set; } = null!;
        public void Awake()
        {
            Logger = base.Logger;
            Instance = this;

            _harmony.PatchAll();
            Logger.LogInfo($"Plugin {ModName} is loaded!");

            DoStuff();
        }

        private void DoStuff()
        {
            Sprite oilLanternSprite = AssetLoader.LoadEmbeddedSprite("OilLantern.png");
            Sprite oilLanternSpriteAlt = AssetLoader.LoadEmbeddedSprite("OilLanternAlt.png");

            ItemRegistry.Register(
                "oillantern",
                new CustomItemInfo
                {
                    fullName = "Oil Lantern",
                    description = "A heavy, old fashioned oil lantern that burns fuel to produce light.",
                    category = "utility",
                    weight = 1.8f,
                    value = 20,
                    usable = false,
                    usableOnLimb = false,
                    decayMinutes = 45f,
                    destroyAtZeroCondition = false,
                    rec = new Recognition(6),
                    tags = "belttool",
                    Light = new LightProperties(),

                }
                .AddSpawnComponent<LanternBehaviour>(),
                oilLanternSpriteAlt
                );

            //constructing the lantern
            RecipeRegistry.Register(new Recipe
            {
                INT = 11,
                category = Recipes.RecipeCategory.Utilities,
                result = new RecipeResult { id = "oillantern", resultCondition = 0.0f },
                items = new List<RecipeItem>
                {
                    new RecipeItem(0f) { specificId = "scrappanel" },
                    new RecipeItem(0f) { specificId = "scrappanel" },
                    new RecipeItem(0f) { specificId = "scrappanel" },
                    new RecipeItem(0f) { specificId = "scraptube" },
                    new RecipeItem(0f) { specificId = "scraptube" },
                    new RecipeItem(0f) { specificId = "flexiglass" },
                    new RecipeItem(0f) { specificId = "flammablepowder" },
                    new RecipeItem(0f) { quality = "hammering", destroyItem = false},
                }
            });

            //refueling the lantern
            RecipeRegistry.Register(new Recipe
            {
                INT = 5,
                category = Recipes.RecipeCategory.Utilities,
                isRepair = true,
                result = new RecipeResult { id = "oillantern", resultCondition = 1.0f },
                items = new List<RecipeItem>
                {
                    new RecipeItem(0.0f) { specificId = "oillantern"},
                    new RecipeItem(250f) { specificId = "oil", isLiquid = true },
                }
            });
        }

        private sealed class LanternBehaviour : MonoBehaviour
        {
            private Item item;
            private SpriteRenderer spriteRenderer;

            Sprite oilLanternSprite = AssetLoader.LoadEmbeddedSprite("OilLantern.png");
            Sprite oilLanternSpriteAlt = AssetLoader.LoadEmbeddedSprite("OilLanternAlt.png");
            AudioClip oilLanternHiss = AssetLoader.LoadEmbeddedAudio("LanternHissLoop.mp3");

            private void Awake()
            {
                item = GetComponent<Item>();
                spriteRenderer = item.GetComponent<SpriteRenderer>();

                CUCoreUtils.playSoundAt(oilLanternHiss, volume: 10.0f, delay: 0f, pitch: 0.5f, position: (Vector2)item.transform.position);
            }

            private void Update()
            {

                if (item.condition >= 0.1f)
                {
                    //Needs to be on update
                    //this creates the variable lighting effect of the lamp flickering
                    CUCoreUtils.SetItemLight(item, new LightProperties
                    {
                        //Apparently a 1.0, 1.0, 1.0 value so divide RGB by 255
                        Color = new Color(1f, 0.25f, 0f),
                        Intensity = (5f + ((Mathf.PerlinNoise1D(Time.time * 0.75f) - 0.5f) * 4.5f)) * Mathf.Clamp(item.condition, 0.25f, 1.0f),
                        PointLightOuterRadius = 37f,
                        PointLightInnerRadius = 2f,
                        PointLightOuterAngle = 360,
                        PointLightInnerAngle = 360,
                        FalloffIntensity = 0.75f,
                        AddLightItem = true,
                    });

                    spriteRenderer.sprite = oilLanternSprite;
                }
                else
                {
                    CUCoreUtils.SetItemLight(item, new LightProperties
                    {
                        //Apparently a 1.0, 1.0, 1.0 value so divide RGB by 255
                        Color = new Color(1f, 0.25f, 0f),
                        Intensity = 0f,
                        PointLightOuterRadius = 35f,
                        PointLightInnerRadius = 0.1f,
                        FalloffIntensity = 0.9f,
                        AddLightItem = true,
                    });

                    spriteRenderer.sprite = oilLanternSpriteAlt;
                }
            }
        }
    }
}
