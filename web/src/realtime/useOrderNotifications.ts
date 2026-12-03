import {
  HttpTransportType,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from "@microsoft/signalr";
import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useState } from "react";
import { getAccessToken } from "../api/client";
import type { OrderChangedNotification } from "../api/types";
import { useAuthStore } from "../auth/session";

export function useOrderNotifications(): HubConnectionState {
  const queryClient = useQueryClient();
  // Depende del usuario, no solo de "hay sesión": el servidor asigna los grupos al conectar,
  // así que otro usuario necesita una conexión nueva.
  const userId = useAuthStore((s) => s.session?.userId);
  const [state, setState] = useState(HubConnectionState.Disconnected);

  useEffect(() => {
    if (!userId) return;
    let active = true;
    const update = (next: HubConnectionState) => {
      if (active) setState(next);
    };

    const refetchOrders = () => {
      void queryClient.invalidateQueries({ queryKey: ["orders"] });
      void queryClient.invalidateQueries({ queryKey: ["store-orders"] });
    };

    const connection = new HubConnectionBuilder()
      .withUrl("/hubs/orders", {
        // Se llama en cada conexión y reconexión: nunca se usa un token caducado.
        accessTokenFactory: async () => (await getAccessToken()) ?? "",
        // Solo WebSockets y sin negociación: no hace falta sticky session entre réplicas.
        skipNegotiation: true,
        transport: HttpTransportType.WebSockets,
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    // El aviso es una PISTA: no pintamos su contenido, volvemos a pedir los datos a la API.
    // Así un aviso duplicado o desordenado no puede dejar la pantalla mal.
    connection.on("OrderChanged", (notification: OrderChangedNotification) => {
      console.info("OrderChanged", notification);
      refetchOrders();
    });

    connection.onreconnecting(() => update(HubConnectionState.Reconnecting));
    connection.onreconnected(() => {
      update(HubConnectionState.Connected);
      refetchOrders(); // Mientras estábamos desconectados pudimos perder avisos.
    });
    connection.onclose(() => update(HubConnectionState.Disconnected));

    connection
      .start()
      .then(() => update(HubConnectionState.Connected))
      // En desarrollo, StrictMode monta, desmonta y vuelve a montar: la primera conexión se para a medias. Es normal.
      .catch(() => update(HubConnectionState.Disconnected));

    return () => {
      active = false;
      void connection.stop();
    };
  }, [userId, queryClient]);

  return state;
}
