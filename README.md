# PocketXNA : launcher iOS pour OneShot: World Machine Edition (ta propre copie)

PocketXNA est une app iOS vide de tout contenu de jeu. Chaque joueur importe le dossier
de **sa** copie achetée de OneShot: World Machine Edition, et l'app le lance avec
MonoGame iOS. Nom volontairement neutre : ni le nom ni le logo « OneShot » dans l'app,
l'icône ou la page de distribution (marques de Future Cat / Degica).

## Règles non négociables
- Aucun fichier du jeu (DLL, `Content/`, `.xnb`, `.bank`, musique) dans le dépôt, l'IPA ou une release.
- L'app ne télécharge jamais rien : la seule source est un dossier choisi par le joueur.
- Pas d'App Store (Apple refuse le chargement de code non inclus). Distribution : Xcode, AltStore, SideStore.
- Les bibliothèques FMOD iOS ne sont pas redistribuées ici : chacun les télécharge sur fmod.com.

## Moteur : correction importante
WME n'utilise **pas** ModShot/mkxp (c'est le OneShot de 2016, sous RPG Maker XP).
WME est un jeu **.NET sur MonoGame**, avec FMOD, SDL et Steamworks.NET. Le portage consiste donc à :
1. embarquer MonoGame.Framework.iOS dans le launcher ;
2. charger au runtime l'assembly .NET du jeu avec l'**interpréteur** .NET iOS (pas de JIT sur iOS) ;
3. rediriger ses dépendances : MonoGame desktop → MonoGame iOS, Steamworks.NET → stub, FMOD → libs statiques.

## Étape 0 (bloquante) : inspecter ta copie
```
python3 -I tools/inspect_game.py "/chemin/vers/OneShot World Machine Edition"
```
Lance-le sur le dossier **Windows** du jeu (Steam → clic droit → Gérer → Parcourir les fichiers).
- « OK : assemblies .NET IL trouvées » → la suite est faisable. Mets le vrai nom de la DLL dans `profiles/oneshot-wme.json` (`gameAssemblyCandidates`).
- « BLOQUANT : aucun IL .NET » → le jeu est compilé en natif (NativeAOT) et ce launcher ne peut pas le charger.

Envoie-moi le rapport JSON (il ne contient que des noms de fichiers et tailles).

## Arborescence
| Chemin | Rôle |
|---|---|
| `src/PocketXNA.Core` | Profils, import/validation dans le bac à sable, chargement de l'assembly, redirections, mapping natif. Multiplateforme. |
| `src/PocketXNA.iOS` | App UIKit : liste des jeux, import via Fichiers, lancement MonoGame. `UseInterpreter=true`. |
| `src/Stubs/Steamworks.NET` | Faux Steamworks.NET (même nom d'assembly) : succès, cloud, overlay désactivés. |
| `profiles/oneshot-wme.json` | Comment reconnaître et lancer WME. |
| `tools/inspect_game.py` | Vérifie IL vs natif sur ta copie. |

## Construire (Mac Intel + iPhone 15 Pro)
1. Xcode 26.x (le dernier possible sur Mac Intel), puis `sudo xcode-select -s /Applications/Xcode.app`.
2. .NET SDK 10 (fixé par global.json) + `dotnet workload install ios` en choisissant une version du workload faite pour Xcode 26
   (les workloads récents exigent Xcode 27, réservé aux Mac Apple silicon) :
   `dotnet workload install ios --from-rollback-file workload-rollback.json` (iOS 26.2, Xcode 26.2).
3. FMOD : télécharger « FMOD Engine » iOS sur fmod.com, copier `libfmod_iphoneos.a` et `libfmodstudio_iphoneos.a` dans `native/fmod/`.
4. `dotnet build src/PocketXNA.iOS -c Release` puis installer l'IPA via SideStore (Apple ID gratuit, 7 jours) ou un compte développeur payant.

## Importer le jeu sur l'iPhone
Copier le dossier du jeu (version Windows) dans Fichiers → Sur mon iPhone → PocketXNA (AirDrop, Finder ou iCloud),
puis dans l'app : toucher « OneShot: World Machine Edition » → choisir le dossier.

## Risques connus (à valider dans l'ordre)
1. **NativeAOT** : si aucune DLL IL, arrêt (voir étape 0).
2. **Version de MonoGame** : la version iOS embarquée doit correspondre à celle du jeu (lue dans le rapport). Ajuster `MonoGame.Framework.iOS` dans le csproj.
3. **API spécifiques desktop** utilisées par le jeu (fenêtre SDL, souris, résolution) : à combler au cas par cas.
4. **Contenu** : `TitleContainer` est redirigé par réflexion vers le dossier importé (`GameHost.RedirectTitleContainer`). Si la version MonoGame ne s'y prête pas, petit patch d'un fork MonoGame.
5. **Shaders / textures** : les effets OpenGL desktop sont en principe compatibles GLES ; les textures DXT sont décompressées en logiciel par MonoGame.
6. **Contrôles tactiles** : manette Bluetooth d'abord (MonoGame la gère) ; une surcouche tactile vient ensuite.
7. **Performances** de l'interpréteur : correctes pour un jeu 2D, à mesurer.
8. **Stub Steamworks** : compléter la surface d'API d'après les erreurs `MissingMethodException` au premier lancement.

## État
Squelette écrit, **non compilé** (pas de SDK iOS disponible ici). Rien n'a encore été testé sur appareil.
