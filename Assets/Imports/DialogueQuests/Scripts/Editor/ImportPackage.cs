using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using System.Linq;

namespace DialogueQuests.EditorTool
{
    /// <summary>
    /// Load 3rd party package and integrate them at import
    /// </summary>

    [InitializeOnLoad]
    public class ImportPackage
    {
        static bool completed = false;

        static ImportPackage()
        {
            AfterCompile();
        }

        static void AfterCompile()
        {
            if (!completed)
            {
                completed = true;

                //Add DIALOGUE_QUESTS symbol
                string symbolDQ = "DIALOGUE_QUESTS";
                if (!HasSymbol(symbolDQ))
                {
                    AddSymbol(symbolDQ);
                }

                //Load InControl
                string symbolIC = "IN_CONTROL";
                bool hasInControl = DoNamespaceExist("InControl", "InControl");
                if (hasInControl && !HasSymbol(symbolIC))
                {
                    AddSymbol(symbolIC);
                }
            }
        }

        private static bool DoNamespaceExist(string assembly_name, string namespace_name)
        {
            System.Reflection.Assembly[] list = System.AppDomain.CurrentDomain.GetAssemblies();
            foreach (System.Reflection.Assembly assembly in list)
            {
                if (assembly.GetName().Name == assembly_name)
                {
                    System.Type[] types = assembly.GetTypes(); 
                    foreach (System.Type type in types)
                    {
                        if (type.Namespace == namespace_name)
                            return true;
                    }
                }
            }
            return false;
        }

        private static void AddSymbol(string symbol)
        {
            BuildTargetGroup buildGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            NamedBuildTarget buildTarget = NamedBuildTarget.FromBuildTargetGroup(buildGroup);
            string defines_string = PlayerSettings.GetScriptingDefineSymbols(buildTarget);
            List<string> all_defines = defines_string.Split(';').ToList();
            string[] symbols = new string[] { symbol };
            all_defines.AddRange(symbols.Except(all_defines));
            PlayerSettings.SetScriptingDefineSymbols(buildTarget, string.Join(";", all_defines.ToArray()));
            Debug.Log("Added " + symbol + " to the Scripting Define Symbols");
        }

        private static bool HasSymbol(string symbol)
        {
            BuildTargetGroup buildGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            NamedBuildTarget buildTarget = NamedBuildTarget.FromBuildTargetGroup(buildGroup);
            string definesString = PlayerSettings.GetScriptingDefineSymbols(buildTarget);
            List<string> allDefines = definesString.Split(';').ToList();
            return allDefines.Contains(symbol);
        }
    }
}