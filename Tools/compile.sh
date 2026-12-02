#!/usr/bin/env bash
# Compila TODO Assets/Scripts con el Roslyn que trae Unity, sin abrir el Editor.
# Es el unico verificador que no es heuristica: si pasa, el Editor compila.
#
# Uso:  bash "Tools/compile.sh"
#
# Vive FUERA de Assets/ a proposito: Unity ignora esta carpeta, asi que el
# script no se pierde cuando se limpia el directorio temporal de la sesion.

set -u

PROJ="C:/Users/EdsonPc/Desktop/Catito/Space Cat/wizards vs goblins"
UNITY="C:/Program Files/Unity/Hub/Editor/2019.2.17f1/Editor/Data"
CSC="$UNITY/Tools/Roslyn/csc.exe"
MONO="$UNITY/MonoBleedingEdge/lib/mono/4.5"
MANAGED="$UNITY/Managed"

OUT_DIR="${TMPDIR:-/tmp}/wvg_compile"
mkdir -p "$OUT_DIR"
RSP="$OUT_DIR/args.rsp"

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

  # UnityEngine.UI no viene con el Editor: esta en el propio proyecto.
  for dll in "$PROJ/Library/ScriptAssemblies/UnityEngine.UI.dll"; do
    [ -f "$dll" ] && echo "/reference:\"$(cygpath -w "$dll" 2>/dev/null || echo "$dll")\""
  done

  find "$PROJ/Assets/Scripts" -name "*.cs" | while read -r f; do
    echo "\"$(cygpath -w "$f" 2>/dev/null || echo "$f")\""
  done
} > "$RSP"

"$CSC" "@$(cygpath -w "$RSP" 2>/dev/null || echo "$RSP")" 2>&1 | grep -v "^Microsoft (R)\|^Copyright\|^$"
status=${PIPESTATUS[0]}

if [ "$status" -eq 0 ]; then
  echo "OK: compila"
else
  echo "FALLA: ver errores arriba"
fi
exit "$status"
