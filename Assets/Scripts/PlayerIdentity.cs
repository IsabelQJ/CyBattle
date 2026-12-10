using Photon.Pun;
using UnityEngine;

// En modo offline los bots se crean con PhotonNetwork.Instantiate, así que su dueño es el
// jugador local: Owner.NickName devolvería el apodo del humano e IsMine sería verdadero.
// El nombre del bot viaja en los datos de instanciación; todo el juego debe pedir aquí
// el nombre del jugador y si lo controla quien está en esta computadora.
public static class PlayerIdentity
{
    const string BotMarker = "bot";

    public static object[] BotData(string botName)
    {
        return new object[] { BotMarker, botName };
    }

    public static bool IsBot(PhotonView view)
    {
        if (view == null)
        {
            return false;
        }
        object[] data = view.InstantiationData;
        return data != null && data.Length >= 2 && (data[0] as string) == BotMarker;
    }

    public static bool IsBot(GameObject player)
    {
        return player != null && IsBot(player.GetComponent<PhotonView>());
    }

    public static string NameOf(PhotonView view)
    {
        if (view == null)
        {
            return "";
        }
        if (IsBot(view))
        {
            return view.InstantiationData[1] as string;
        }
        return view.Owner != null ? view.Owner.NickName : "";
    }

    public static string NameOf(GameObject player)
    {
        return player == null ? "" : NameOf(player.GetComponent<PhotonView>());
    }

    // Jugador controlado con teclado y mouse en esta computadora (no un bot).
    // En línea equivale a IsMine, porque ahí no hay bots.
    public static bool IsLocalHuman(PhotonView view)
    {
        return view != null && view.IsMine && !IsBot(view);
    }
}
