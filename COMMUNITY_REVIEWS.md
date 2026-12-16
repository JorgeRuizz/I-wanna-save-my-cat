# Comentarios de la comunidad

El menú de pausa y Game Over incluye una opción junto a Créditos. Abre los comentarios guardados, con navegación entre publicaciones, desplazamiento y enlaces al original. Los comentarios se muestran en el idioma del juego cuando existe una traducción.

## Añadir o editar comentarios

Edita Assets/Resources/Community/Reviews.json. Cada elemento de reviews tiene estos campos.

- author: nombre que aparecerá sobre el comentario.
- date: fecha que se mostrará en el encabezado.
- sourceUrl: dirección HTTP o HTTPS del comentario original.
- body: texto en español con etiquetas HTML sencillas.
- bodyEn: traducción inglesa opcional con el mismo formato. Si falta, se muestra body.

Ejemplo

~~~json
{
  "reviews": [
    {
      "author": "Nombre",
      "date": "2026-12-16",
      "sourceUrl": "https://itch.io/post/18276140",
      "body": "<p><strong>Buen juego</strong> ❤️</p><p>Visita <a href=\"https://www.youtube.com/watch?v=RWY-eT80ZGo\">GLORIA</a>.</p>"
    }
  ]
}
~~~

Se admiten p, br, h2, strong, b, em, i, del, s y enlaces a HTTP o HTTPS. Los enlaces aparecen subrayados y se abren al pulsarlos. Los emojis de los comentarios iniciales tienen dibujos de píxeles propios. Para añadir otro emoji con dibujo, amplía Codepoints y Painter.Draw en ReviewEmojiArt.cs.

Guarda el JSON antes de compilar. Los comentarios se incluyen en la build y se cargan al abrir la sección. La API pública documentada de itch.io no incluye una consulta de comentarios, por lo que la lista se mantiene manualmente. El enlace de GLORIA conserva su destino original.

