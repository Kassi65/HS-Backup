HS-Backup 2.5.0
===============
HubeSoft – MIT License – https://hubesoft.de

Sauvegarde des dossiers (avec leurs sous-dossiers) et des fichiers isolés dans
un dossier cible – par exemple sur un disque dur externe, une clé USB ou un
lecteur réseau. La sauvegarde est une simple copie avec la même arborescence ;
vous pouvez récupérer vos fichiers à tout moment avec l’Explorateur Windows.

Sa particularité est la rapidité : HS-Backup copie plusieurs fichiers à la fois
et ne lit chaque dossier qu’une seule fois. Lors d’un test (4 040 fichiers,
537 Mo), HS-Backup a sauvegardé plus de deux fois plus vite que Robocopy et
environ sept fois plus vite que l’Explorateur Windows ; vers un lecteur réseau
(NAS), un tiers plus vite que Robocopy. Toutes les mesures se trouvent sur
https://github.com/Kassi65/HS-Backup/blob/main/README.fr.md#vitesse

Installation
------------
Configuration requise : Windows 10 ou 11 (64 bits).

Avec le programme d’installation (recommandé) :
  Lancez HS-Backup_Setup.exe et suivez l’assistant. Aucun droit d’administrateur
  n’est nécessaire. HS-Backup se trouve ensuite dans le menu Démarrer ;
  désinstallez-le via Paramètres Windows > Applications.

Remarque sur Windows SmartScreen :
  Le programme et l’installateur ne sont pas signés numériquement. Au premier
  démarrage, Windows peut donc afficher « Windows a protégé votre ordinateur »
  ou « Éditeur inconnu ». Lancez-le via « Informations complémentaires » >
  « Exécuter quand même ».

Sans installation (version portable) :
  Décompressez le fichier ZIP et double-cliquez sur HS-Backup.exe.

Langue
------
HS-Backup existe en français, anglais, allemand et espagnol. Au premier
démarrage, la langue d’affichage de Windows est utilisée (l’anglais si Windows
utilise une autre langue). Vous pouvez la changer à tout moment dans le menu
« Langue » ; le changement est immédiat. Le paramètre /lang:de, /lang:en,
/lang:es ou /lang:fr fixe la langue pour ce seul démarrage.

Utilisation
-----------
1. Faites glisser des dossiers ou des fichiers dans la fenêtre, ou choisissez-les
   avec « Ajouter un dossier … » ou « Ajouter des fichiers … ». Les dossiers sont
   toujours sauvegardés avec leurs sous-dossiers.
2. Choisissez le dossier cible (p. ex. E:\ ou \\Serveur\Partage) et indiquez au
   besoin un « Sous-dossier dans la cible » (p. ex. HSBackup ou PC-Bureau) : la
   sauvegarde est alors placée dans ce dossier, à l’intérieur de la cible.
   Plusieurs PC ou tâches peuvent ainsi partager la même cible. La ligne
   « Exemple » montre où une source sera copiée.
3. Cliquez sur « Lancer la sauvegarde ».

La tâche (sources, cible, options) est enregistrée automatiquement au lancement
de la sauvegarde. Au premier démarrage, il s’agit de la tâche par défaut
  %APPDATA%\HubeSoft\HS-Backup\default.bu
Le menu « Fichier » permet de créer, d’ouvrir et d’enregistrer d’autres tâches.
Au démarrage suivant, la dernière tâche ouverte ou enregistrée est rechargée.

Options
-------
Copier :
  uniquement les fichiers modifiés et nouveaux (par défaut)
    Un fichier est copié s’il manque dans la cible, si sa taille diffère ou si
    la source est plus récente. Les exécutions suivantes sont donc rapides.
  tous les fichiers
    Copie tout à chaque fois.
Lettres de lecteur en dossiers (Disk_C) :
  Crée dans la cible un dossier par lecteur (Disk_C, Disk_D …). Utile si les
  sources proviennent de plusieurs lecteurs. Les chemins réseau sont toujours
  placés sous UNC_Serveur\Partage.
Évaluer le bit d’archive puis le réinitialiser :
  Copie aussi tous les fichiers dont le bit d’archive est activé, puis le
  désactive après la copie.
Conserver les dates des dossiers (création, modification) de la source
(activé par défaut) :
  Les dossiers de la cible reçoivent les mêmes dates de création et de
  modification que ceux de la source, y compris les dossiers déjà présents
  d’anciennes sauvegardes. Si l’option est désactivée, les dossiers portent la
  date de la sauvegarde.
  Remarque : certains lecteurs réseau (p. ex. le NAS d’une FRITZ!Box)
  n’enregistrent pas la date de création ; seule la date de modification y est
  appliquée, et l’Explorateur l’affiche alors aussi comme date de création.
Limite d’erreurs :
  Les fichiers illisibles (p. ex. parce qu’ils sont ouverts) sont ignorés et
  indiqués dans le journal. Si le nombre d’erreurs dépasse la valeur indiquée,
  la sauvegarde est annulée (1000 par défaut).
Nouvelles tentatives en cas d’erreur :
  Si un fichier ne peut pas être copié (p. ex. brièvement verrouillé ou réseau
  interrompu), une nouvelle tentative a lieu après une seconde, autant de fois
  qu’indiqué (0 à 100, 1 par défaut). L’erreur n’est comptée que si toutes les
  tentatives échouent.
Copies simultanées :
  Nombre de fichiers que HS-Backup copie en même temps (1 à 32, 4 par défaut).
  Une valeur plus élevée accélère les SSD et les lecteurs réseau ; pour les
  disques durs classiques (à plateaux), 1 est souvent le plus rapide.

Remarques
---------
- Aucun fichier n’est supprimé dans la cible : ce qui a été supprimé à la source
  reste dans la sauvegarde.
- Aucun fichier à moitié copié ne subsiste : si une exécution est annulée,
  HS-Backup supprime le fichier en cours de copie. Un fichier déjà présent dans
  la cible n’est remplacé qu’une fois la nouvelle version entièrement copiée
  (fichier temporaire *.hsbu-part).
- Les dates de modification et de création des fichiers sont conservées ; les
  fichiers en lecture seule de la cible sont écrasés.
- La Corbeille, « System Volume Information », les liens vers d’autres dossiers
  (jonctions) et le dossier cible lui-même, s’il se trouve dans une source, sont
  ignorés.
- Les chemins de plus de 260 caractères sont pris en charge.
- Après chaque exécution, la liste affiche le résultat de chaque source.
  « Afficher le journal » ouvre le journal détaillé avec toutes les erreurs ;
  les 30 derniers journaux de chaque tâche sont conservés dans
  %LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle
- « Fichier > Créer un raccourci sur le Bureau … » crée un raccourci qui exécute
  la tâche immédiatement par double-clic.
- Menu « Apparence » : « Système » (par défaut) suit le réglage Windows du mode
  clair ou sombre ; vous pouvez aussi choisir toujours « Clair » ou « Sombre ».
  L’apparence et la langue sont enregistrées dans
  %APPDATA%\HubeSoft\HS-Backup\einstellungen.ini
- Clavier : Alt affiche les touches d’accès ; Tab passe d’un champ à l’autre et
  Suppr retire les sources sélectionnées.
- Accessibilité : la police suit le réglage Windows « Taille du texte » (au
  moins 10 pt), tous les textes respectent le contraste minimal WCAG 2.1 AA et
  les messages d’état sont annoncés aux lecteurs d’écran. Un thème de contraste
  Windows est appliqué automatiquement.

Ligne de commande et Planificateur de tâches
--------------------------------------------
  HS-Backup.exe                    ouvre la dernière tâche utilisée
  HS-Backup.exe tâche.bu           ouvre la tâche et la lance immédiatement
  HS-Backup.exe tâche.bu /auto     la lance puis ferme sans demander
  HS-Backup.exe /?                 affiche l’aide

Une tâche indiquée sans chemin est recherchée dans %APPDATA%\HubeSoft\HS-Backup
et à côté de HS-Backup.exe.

Codes de sortie : 0 = sans erreur, 1 = avec erreurs, 2 = annulé,
                  3 = tâche introuvable ou non valide,
                  4 = la tâche est déjà en cours.

Sauvegarde régulière avec le Planificateur de tâches Windows :
  Créer une tâche > action « Démarrer un programme » > programme : HS-Backup.exe,
  arguments : "C:\Chemin\vers\tâche.bu" /auto

Programme en ligne de commande HS-Backup-cli.exe (sans fenêtre)
---------------------------------------------------------------
HS-Backup-cli.exe se trouve à côté de HS-Backup.exe et sauvegarde sans fenêtre ;
la progression et le résultat s’affichent dans la console. Les sources et la
cible peuvent être indiquées directement, sans fichier .bu :

  HS-Backup-cli.exe tâche.bu [options]
  HS-Backup-cli.exe /source <chemin> [/source <chemin> ...] /target <dossier> [options]

  /source <chemin>     dossier (avec sous-dossiers) ou fichier ; répétable
  /target <dossier>    dossier cible (lecteur, dossier ou \\Serveur\Partage)
  /folder <nom>        sous-dossier dans la cible
  /all                 copier tous les fichiers (par défaut : uniquement les
                       fichiers modifiés et nouveaux)
  /changed             copier uniquement les fichiers modifiés et nouveaux
  /drivefolders        un dossier par lecteur dans la cible (Disk_C ...)
  /archivebit          évaluer le bit d’archive puis le réinitialiser
  /foldertime          conserver les dates des dossiers de la source (par
                       défaut)
  /nofoldertime        ne pas conserver les dates des dossiers
  /errorlimit <n>      annuler après plus de n erreurs (1000 par défaut)
  /retries <n>         nouvelles tentatives par fichier après une erreur, 0-100
                       (1 par défaut)
  /parallel <n>        fichiers copiés en même temps, 1-32 (4 par défaut)
  /save <fichier.bu>   enregistrer la tâche en fichier .bu sans sauvegarder
  /silent              pas d’indicateur de progression, seulement le résultat
  /lang:de|en|es|fr    langue pour cet appel
  /?                   aide

Avec un fichier .bu, les options complètent ou remplacent ses réglages. Ctrl+C
annule proprement l’exécution. Les codes de sortie sont les mêmes que ci-dessus
et le journal est enregistré comme avec HS-Backup.exe. Les paramètres allemands
des versions précédentes (/quelle, /ziel, /ordner, /alle, /ruhig ...) restent
valables.

Exemples :
  HS-Backup-cli.exe /source "C:\Mes fichiers" /source C:\Mail\post.pst /target E:\ /folder PC1
  HS-Backup-cli.exe tâche.bu /all /retries 3
  HS-Backup-cli.exe /source C:\Donnees /target \\nas\backup /save C:\Taches\nas.bu

Les tâches de HS-Backup 1.x (*.bu) peuvent être ouvertes telles quelles.

Licence
-------
HS-Backup : MIT License, Copyright (c) 1999-2026 HubeSoft (voir LICENSE.txt).

Site web : https://hubesoft.de
Code source et téléchargements : https://github.com/Kassi65/HS-Backup

Versions
--------
2.5.0  Les fichiers de tâche (.bu) utilisent désormais des clés anglaises
       (Target, Retries ...). Les tâches à clés allemandes s'ouvrent toujours ;
       les versions antérieures à 2.5 ne lisent pas les nouvelles clés.
2.4.0  En plus de l’allemand, désormais en anglais, espagnol et français :
       fenêtre, installation, aide, journaux et ligne de commande. La langue
       suit Windows et peut être changée dans le menu « Langue ». La ligne de
       commande dispose maintenant de paramètres anglais (/source,
       /target ...) ; les paramètres allemands restent valables.
2.3.2  Correction d’un plantage lors du retrait des sources sélectionnées.
2.3.1  Les dates des dossiers sont appliquées bien plus vite à la fin de la
       sauvegarde : uniquement là où elles diffèrent, pour plusieurs dossiers à
       la fois et avec un seul accès par dossier. Sur les lecteurs réseau sans
       date de création (p. ex. le NAS d’une FRITZ!Box), elles ne sont plus
       réécrites à chaque exécution.
2.3.0  Sauvegarde nettement plus rapide : plusieurs fichiers copiés à la fois
       (nouvelle option « Copies simultanées », 1 à 32, 4 par défaut ; ligne de
       commande /parallel), chaque dossier n’est lu qu’une fois et les gros
       fichiers sont copiés sans passer par le cache de Windows.
2.2.1  Les dossiers de la cible reçoivent désormais aussi la date de
       modification de la source (celle qu’affiche l’Explorateur).
2.2.0  Nouvelle option pour conserver la date de création des dossiers de la
       source (activée par défaut).
2.1.0  Programme en ligne de commande HS-Backup-cli.exe : sauvegarde sans
       fenêtre, sources et cible en paramètres. Nouvelle option « Nouvelles
       tentatives en cas d’erreur » (0 à 100, 1 par défaut). La dernière tâche
       utilisée est chargée au démarrage.
2.0.1  Liens vers le site https://hubesoft.de (menu « Aide », boîte « À
       propos », liste des applications Windows).
2.0.0  Réécriture en C# en programme 64 bits : nouveau design (clair, sombre,
       contraste), glisser-déposer, résultat par source, journaux, mode
       automatique avec codes de sortie, chemins longs, accessible. Plus besoin
       de fichier de licence : HS-Backup est désormais libre (MIT).
1.3    Dernière version pour Visual Basic 6 (1999–2003).
