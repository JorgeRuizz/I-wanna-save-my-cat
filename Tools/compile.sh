#!/usr/bin/env bash
# Compila TODO el codigo del proyecto con el Roslyn que trae Unity, sin abrir
# el Editor. Es el unico verificador que no es heuristica: si pasa, el Editor
# compila.
#
# SON DOS PASADAS, igual que las dos que hace Unity:
#
#   1. Assets/Scripts  -> Game.dll    (el juego)
#   2. Assets/Editor   -> Editor.dll  (las herramientas del Editor)
#
# LA SEGUNDA FALTABA, y es un agujero que ya costo caro: un error en un script
# de Editor frena el Editor ENTERO —no deja entrar a play ni construir— y este
# script decia "OK: compila" igual, porque nunca habia mirado esa carpeta.
# Un verificador que no mira la mitad del codigo da permiso para seguir con el
# proyecto roto, que es exactamente lo que no puede pasar.
#
# Uso:  bash "Tools/compile.sh"
#
# Vive FUERA de Assets/ a proposito: Unity ignora esta carpeta, asi que el
# script no se pierde cuando se limpia el directorio temporal de la sesion.

set -u

# EL PROYECTO ES EL QUE CUELGA DE ESTE SCRIPT, no una ruta escrita a mano.
#
# Estaba clavada a la copia del Escritorio, y el repo se mudo: durante un lote
# entero este script dijo "OK: compila" sin haber leido ni uno de los archivos
# que se acababan de tocar —compilaba la copia vieja, que por supuesto
# compilaba—. Un verificador que no mira lo que verificas es peor que no
# tenerlo, porque da permiso para seguir.
#
# Derivada del propio script no puede volver a desincronizarse: Tools/ vive al
# lado de Assets/.
PROJ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY="C:/Program Files/Unity/Hub/Editor/2019.2.17f1/Editor/Data"
CSC="$UNITY/Tools/Roslyn/csc.exe"
MONO="$UNITY/MonoBleedingEdge/lib/mono/4.5"
MANAGED="$UNITY/Managed"

OUT_DIR="${TMPDIR:-/tmp}/wvg_compile"
mkdir -p "$OUT_DIR"
RSP="$OUT_DIR/args.rsp"
RSP_EDITOR="$OUT_DIR/editor.rsp"

# Las rutas van en un response file, entrecomilladas y una por linea:
# "Space Cat" y "wizards vs goblins" tienen espacios y csc las parte.
{
  echo "/target:library"
  echo "/nostdlib+"
  echo "/noconfig"
  # Unity 2019.2 compila en C# 7.3; sin esto, cosas como el literal
  # default() corto de GridPathfinder explotan con CS8107.
  echo "/langversion:latest"
  echo "/out:\"$(cygpath -w "$OUT_DIR/Game.dll" 2>/dev/null || echo "$OUT_DIR/Game.dll")\""

  for dll in "$MONO/mscorlib.dll" "$MONO/System.dll" "$MONO/System.Core.dll" \
             "$MONO/System.Xml.dll" "$MONO/Facades/netstandard.dll"; do
    echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
  done

  for dll in "$MANAGED"/UnityEngine/UnityEngine*.dll; do
    echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
  done

  # UnityEngine.UI y TextMeshPro no vienen con el Editor: estan compilados en
  # el propio proyecto. Si falta alguno, los scripts que los usan tiran CS0246
  # y el lote entero se lee como roto sin estarlo.
  for dll in "$PROJ/Library/ScriptAssemblies/UnityEngine.UI.dll"              "$PROJ/Library/ScriptAssemblies/Unity.TextMeshPro.dll"; do
    [ -f "$dll" ] && echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
  done

  find "$PROJ/Assets/Scripts" -name "*.cs" | while read -r f; do
    echo "\"$(cygpath -w "$f" 2>/dev/null || echo "$f")\""
  done
} > "$RSP"

"$CSC" "@$(cygpath -w "$RSP" 2>/dev/null || echo "$RSP")" 2>&1 | grep -v "Microsoft (R)\|^Copyright\|warning CS2023\|^$"
status=${PIPESTATUS[0]}

if [ "$status" -ne 0 ]; then
  echo "FALLA: ver errores arriba (Assets/Scripts)"
  exit "$status"
fi

# ====================== SEGUNDA PASADA: Assets/Editor ======================
#
# Las herramientas del Editor se compilan APARTE y con otras referencias, que
# es como las compila Unity:
#
#  - `UnityEditor.dll`, que el juego no puede usar.
#  - El Game.dll que acaba de salir de la primera pasada, por si alguna
#    herramienta toca tipos del juego.
#  - Las FACADES ENTERAS y no solo `netstandard`: los importadores de audio
#    usan DLLs de terceros (Concentus) compiladas contra .NET Standard, y sin
#    las facades de `System.IO` y `System.Runtime` tiran CS0012 que no son
#    errores de verdad. Un verificador que avisa de problemas inventados se
#    termina ignorando, que es la otra forma de no tener verificador.
#  - Cualquier .dll que viva dentro de Assets, buscada y no escrita a mano:
#    asi una libreria nueva no rompe este script.
if [ -d "$PROJ/Assets/Editor" ]; then
  {
    echo "/target:library"
    echo "/nostdlib+"
    echo "/noconfig"
    echo "/langversion:latest"
    echo "/out:\"$(cygpath -w "$OUT_DIR/Editor.dll" 2>/dev/null || echo "$OUT_DIR/Editor.dll")\""

    for dll in "$MONO/mscorlib.dll" "$MONO/System.dll" "$MONO/System.Core.dll" \
               "$MONO/System.Xml.dll" "$MONO"/Facades/*.dll; do
      echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
    done

    for dll in "$MANAGED"/UnityEngine/UnityEngine*.dll "$MANAGED/UnityEditor.dll"; do
      echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
    done

    for dll in "$PROJ/Library/ScriptAssemblies/UnityEngine.UI.dll" \
               "$PROJ/Library/ScriptAssemblies/Unity.TextMeshPro.dll" \
               "$OUT_DIR/Game.dll"; do
      [ -f "$dll" ] && echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
    done

    find "$PROJ/Assets" -name "*.dll" | while read -r dll; do
      echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
    done

    find "$PROJ/Assets/Editor" -name "*.cs" | while read -r f; do
      echo "\"$(cygpath -w "$f" 2>/dev/null || echo "$f")\""
    done
  } > "$RSP_EDITOR"

  "$CSC" "@$(cygpath -w "$RSP_EDITOR" 2>/dev/null || echo "$RSP_EDITOR")" 2>&1 \
    | grep -v "Microsoft (R)\|^Copyright\|warning CS2023\|^$"
  status=${PIPESTATUS[0]}

  if [ "$status" -ne 0 ]; then
    echo "FALLA: ver errores arriba (Assets/Editor)"
    exit "$status"
  fi
fi

echo "OK: compila"
exit 0
