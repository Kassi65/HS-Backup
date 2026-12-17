# HS-Backup

[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Français**

**La sauvegarde rapide pour Windows.** HS-Backup sauvegarde dossiers et fichiers **plus de deux fois plus vite que Robocopy** et **environ sept fois plus vite que l’Explorateur Windows** – sur un disque externe, une clé USB ou un lecteur réseau ([mesures](#vitesse)). Pour cela, il copie plusieurs fichiers à la fois, ne lit chaque dossier qu’une fois et copie les gros fichiers sans passer par le cache de Windows.

La sauvegarde est une copie ordinaire avec la même arborescence et peut être récupérée à tout moment avec l’Explorateur. Les exécutions suivantes ne copient que ce qui est nouveau ou modifié.

<p>
  <img src="docs/screenshot-fr-hell.png" alt="HS-Backup en apparence claire après une sauvegarde" width="49%">
  <img src="docs/screenshot-fr-dunkel.png" alt="HS-Backup en apparence sombre après une sauvegarde" width="49%">
</p>

## Fonctions

- Sources par glisser-déposer ou boîte de sélection : dossiers entiers avec sous-dossiers ou fichiers isolés
- Copier uniquement les fichiers modifiés et nouveaux (par défaut) ou toujours tous les fichiers
- En option un dossier par lecteur (`Disk_C` …) et évaluation du bit d’archive
- Les dates des dossiers (création et modification) sont reprises de la source (désactivable)
- Copie plusieurs fichiers à la fois (4 par défaut, réglable de 1 à 32) avec la fonction de copie rapide de Windows `CopyFile2`
- Nouvelles tentatives réglables en cas d’erreur (p. ex. fichiers brièvement verrouillés ou coupures réseau)
- Aucun fichier à moitié copié après une annulation ; horodatages conservés ; chemins longs (> 260 caractères)
- Résultat par source dans la liste et journal détaillé à chaque exécution
- Plusieurs tâches de sauvegarde (`*.bu`), un raccourci sur le Bureau par tâche
- Mode automatique avec codes de sortie pour le Planificateur de tâches Windows
- Programme en ligne de commande `HS-Backup-cli.exe` : sauvegarde sans fenêtre, sources et cible en paramètres, progression dans la console
- Français, anglais, allemand et espagnol – suit la langue de Windows, modifiable à tout moment (fenêtre, installation, journaux, ligne de commande)
- Apparence claire et sombre (suit Windows par défaut), thèmes de contraste Windows
- Accessible : contraste minimal selon WCAG 2.1 AA, police suivant la taille du texte de Windows, entièrement utilisable au clavier, messages d’état pour les lecteurs d’écran
- Programme 64 bits, aucun environnement d’exécution à installer

## Vitesse

Nous avons mesuré la sauvegarde de **4 040 fichiers totalisant 537 Mo** (4 000 petits fichiers de 1 à 64 Ko dans 220 dossiers et 40 fichiers de 10 Mo chacun) – une fois vers une cible vide (*copier*), puis une seconde fois sans modification (*vérifier* : comparer seulement, ne rien copier). Après chaque exécution, nous avons vérifié que tous les fichiers étaient complets dans la cible.

| Programme | Copier en local | Vérifier en local | Copier NAS | Vérifier NAS |
|---|---:|---:|---:|---:|
| **HS-Backup** (par défaut : 4 à la fois) | **4,2 s** | 0,31 s | **109 s** | 2,0 s |
| **HS-Backup** (8 à la fois) | **4,1 s** | 0,30 s | **96 s** | 3,7 s |
| Robocopy | 9,0 s | 0,18 s | 144 s | 1,3 s |
| Robocopy `/MT:8` (8 threads) | 4,7 s | 0,08 s | 82 s ⚠️ incomplet | – |
| Explorateur Windows | 31,0 s | 30,0 s¹ | interrompu² | – |

- **Local :** d’un SSD NVMe vers un second SSD (SATA) dans le même PC sous Windows 11, médiane de trois exécutions. **NAS :** via le réseau domestique vers un NAS FRITZ!Box (Samba), une exécution chacun.
- Robocopy a été lancé avec les options correspondant au comportement de HS-Backup : `/E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /XJ /FFT`.
- ⚠️ Robocopy `/MT:8` a signalé des erreurs (code de sortie 9) avec le NAS lors de deux mesures et **n’avait pas copié tous les fichiers** ; seule une nouvelle exécution les a récupérés. HS-Backup a tout copié à chaque exécution.
- ¹ L’Explorateur ne peut pas copier « uniquement les changements » et remplace tous les fichiers à la seconde exécution.
- ² La copie de l’Explorateur (shell) vers le NAS s’est interrompue sur une « erreur réseau inattendue ».

**Résultat :** pour la copie, HS-Backup est en local plus de deux fois plus rapide que Robocopy avec ses réglages par défaut, un peu plus rapide que Robocopy avec 8 threads et environ sept fois plus rapide que l’Explorateur. Vers le NAS, HS-Backup est un tiers plus rapide que Robocopy – et, contrairement à Robocopy `/MT:8`, complet. Pour la simple vérification de données inchangées, tous les programmes sauf l’Explorateur terminent en une fraction de seconde à quelques secondes.

**Astuce :** le réglage *Copies simultanées* (4 par défaut) peut être augmenté pour les SSD et les lecteurs réseau ; pour les disques durs classiques à plateaux, 1 est souvent le plus rapide.

## Téléchargement et installation

Configuration requise : Windows 10 ou 11 (64 bits). Le .NET Framework 4.8 nécessaire est inclus dans Windows.

La page [**Releases**](https://github.com/Kassi65/HS-Backup/releases/latest) propose :

| Fichier | Description |
|---|---|
| `HS-Backup_Setup.exe` | Programme d’installation (recommandé) en français, anglais, allemand et espagnol. Installe sans droits d’administrateur pour l’utilisateur actuel ou, en option (avec droits d’administrateur), pour tous ; entrée dans le menu Démarrer, désinstallation via *Paramètres › Applications*. |
| `HS-Backup.zip` | Version portable : décompresser et lancer `HS-Backup.exe`. |

> **Remarque sur SmartScreen :** le programme et l’installateur ne sont pas signés numériquement. Windows peut donc afficher au premier démarrage « Windows a protégé votre ordinateur ». Lancez-le via *Informations complémentaires › Exécuter quand même*.

## Utilisation

1. Faites glisser des dossiers ou des fichiers dans la fenêtre (ou cliquez sur la zone de dépôt).
2. Choisissez le dossier cible et, au besoin, un *Sous-dossier dans la cible* (p. ex. `HSBackup` ou `PC-Bureau`) où la sauvegarde sera placée ; la ligne *Exemple* indique la destination.
3. Cliquez sur **Lancer la sauvegarde**.

La tâche est enregistrée au lancement (la première fois : `%APPDATA%\HubeSoft\HS-Backup\default.bu`) ; au démarrage suivant, la dernière tâche utilisée est rechargée. Les journaux se trouvent dans `%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle`.

### Langue

Le programme utilise la langue d’affichage de Windows (l’anglais si ce n’est pas l’une des quatre). Changez-la dans le menu *Langue*, ou pour un seul démarrage avec `/lang:de`, `/lang:en`, `/lang:es` ou `/lang:fr`.

### Ligne de commande et Planificateur de tâches

```text
HS-Backup.exe                   ouvre la dernière tâche utilisée
HS-Backup.exe tâche.bu          ouvre la tâche et la lance immédiatement
HS-Backup.exe tâche.bu /auto    la lance puis ferme sans demander
HS-Backup.exe /?                affiche l’aide
```

Codes de sortie : `0` sans erreur, `1` avec erreurs, `2` annulé, `3` tâche introuvable ou non valide, `4` la tâche est déjà en cours.

### Programme en ligne de commande sans fenêtre

`HS-Backup-cli.exe` se trouve à côté de `HS-Backup.exe`, sauvegarde sans fenêtre et affiche la progression et le résultat dans la console. Les sources et la cible peuvent être indiquées directement, sans fichier `.bu`. Avec un fichier `.bu`, les options complètent ou remplacent ses réglages.

```text
HS-Backup-cli.exe tâche.bu [options]
HS-Backup-cli.exe /source <chemin> [/source <chemin> …] /target <dossier> [options]

/source <chemin>      dossier (avec sous-dossiers) ou fichier ; répétable
/target <dossier>     dossier cible (lecteur, dossier ou \\Serveur\Partage)
/folder <nom>         sous-dossier dans la cible
/all                  copier tous les fichiers (par défaut : uniquement modifiés et nouveaux)
/changed              copier uniquement les fichiers modifiés et nouveaux
/drivefolders         un dossier par lecteur dans la cible (Disk_C …)
/archivebit           évaluer le bit d’archive puis le réinitialiser
/foldertime           conserver les dates des dossiers de la source (par défaut)
/nofoldertime         ne pas conserver les dates des dossiers
/errorlimit <n>       annuler après plus de n erreurs (1000 par défaut)
/retries <n>          nouvelles tentatives par fichier après une erreur, 0–100 (1 par défaut)
/parallel <n>         fichiers copiés en même temps, 1–32 (4 par défaut)
/save <fichier.bu>    enregistrer la tâche en fichier .bu sans sauvegarder
/silent               pas d’indicateur de progression, seulement le résultat
/lang:de|en|es|fr     langue pour cet appel
/?                    aide
```

Exemples :

```bat
HS-Backup-cli.exe /source "C:\Mes fichiers" /source C:\Mail\post.pst /target E:\ /folder PC1
HS-Backup-cli.exe tâche.bu /all /retries 3
HS-Backup-cli.exe /source C:\Donnees /target \\nas\backup /save C:\Taches\nas.bu
```

Ctrl+C annule proprement (code de sortie `2`) ; les codes de sortie et les journaux sont les mêmes qu’avec `HS-Backup.exe`. Les paramètres allemands des versions précédentes (`/quelle`, `/ziel`, `/alle`, `/ruhig` …) restent valables.

### Format du fichier de tâche

Les clés du fichier de tâche sont en anglais et identiques dans toutes les langues :

```text
#Target = E:\              dossier cible
#Folder = \HSBackup\       sous-dossier dans la cible
#ChangedOnly = 1           0 = tous les fichiers, 1 = uniquement les modifiés
#DriveFolders = 0          1 = dossiers Disk_C, etc. dans la cible
#ArchiveBit = 0            1 = évaluer et réinitialiser le bit d’archive
#ErrorLimit = 1000         limite d’erreurs
#Retries = 1               nouvelles tentatives par fichier après une erreur (0–100)
#Parallel = 4              fichiers copiés en même temps (1–32)
#FolderTime = 1            1 = conserver les dates des dossiers de la source
C:\Users\Name\Documents\*.*
C:\Users\Name\Desktop\Important.txt
```

Les explications à droite ne font pas partie du fichier. Les tâches avec les clés allemandes des versions précédentes (y compris HS-Backup 1.x) s’ouvrent sans modification ; à l’enregistrement, les clés anglaises sont écrites, et les versions antérieures à 2.5 ne les comprennent pas.

D’autres informations se trouvent dans [ReadMe.fr.txt](ReadMe.fr.txt), également livré avec le programme.

## Compiler soi-même

Nécessaire : un [.NET SDK](https://dotnet.microsoft.com/download) récent (testé avec .NET 10) et, pour l’installateur, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                               # tests, programme, ZIP et installateur → dist\
dotnet test tests\HSBackup.Tests          # tests seuls
```

La version n’est tenue à jour que dans `src\Directory.Build.props`. Le dossier `legacy\vb6` contient le code source de la version 1.x en Visual Basic 6, à titre de référence.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Les fichiers du programme et l’installation sont compilés depuis ce dépôt par GitHub Actions ([release.yml](.github/workflows/release.yml)) et signés via SignPath ; chaque signature est approuvée manuellement.

Confidentialité : le programme ne transmet aucune information à d’autres systèmes du réseau, sauf demande expresse de l’utilisateur ou de la personne qui l’installe ou l’utilise. (Original : « This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. »)

## Licence

HS-Backup est publié sous la [MIT License](LICENSE.txt) – © 1999–2026 [HubeSoft](https://hubesoft.de).

Page du programme : [hubesoft.de/projekte/hs-backup](https://hubesoft.de/projekte/hs-backup/)

Autres programmes et informations : **[hubesoft.de](https://hubesoft.de)**
