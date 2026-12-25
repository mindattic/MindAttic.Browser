import { BridgeClient, BridgeConnection, BridgeError, isBridgeError } from "@mindattic/electron-bridge";
import { createTypedClient, type TypedClient } from "@mindattic/electron-bridge/contract";
import { DEFAULT_MAX_FRAME_BYTES, loopbackEndpoint } from "@mindattic/electron-bridge/main";
import type { BackendSupervisor } from "@mindattic/electron-main";
import contract from "../../contract";

/** More than the JSON-RPC envelope around a call's params takes. */
const ENVELOPE_BYTES = 1024;

const megabytes = (bytes: number): string => `${(bytes / 1024 / 1024).toFixed(1)} MB`;

/**
 * A message over the kit's limit closes the connection, and every call waiting on it fails. So one is refused here,
 * before it is sent. Only a screenshot can be that large.
 */
function refuseTooLarge(method: string, params: object): void {
  const size = Buffer.byteLength(JSON.stringify(params)) + ENVELOPE_BYTES;
  if (size <= DEFAULT_MAX_FRAME_BYTES) return;
  throw new BridgeError(
    "refused",
    `The picture is too large to save: it takes ${megabytes(size)} to send, and at most ${megabytes(DEFAULT_MAX_FRAME_BYTES)} can be sent. A smaller window gives a smaller picture.`,
    { method },
  );
}

/** The main process's own connection to the UiHost. */
export interface UiHostLink {
  readonly isOpen: boolean;
  /** Fails at once with `notConnected`, and nothing sent, while there is no connection. */
  readonly call: TypedClient<typeof contract>["call"];
  /** Calls `listener` each time a connection opens. */
  onOpen(listener: () => void): void;
}

/** Connects to the UiHost the kit supervises, and again each time it comes back, until the app quits. */
export function linkUiHost(backend: BackendSupervisor): UiHostLink {
  const client = new BridgeClient({
    transport: async () => {
      await backend.refresh();
      return loopbackEndpoint(backend.target)();
    },
    token: backend.token,
    client: "electron-main",
    role: "electron",
  });
  const connection = new BridgeConnection(client, { retryUnauthorizedOnce: true });
  const api = createTypedClient(contract, {
    client: {
      call: async (method, params = {}, options) => {
        refuseTooLarge(method, params);
        return connection.call(method, params, options);
      },
    },
  });
  backend.onStateChange((state) => {
    if (state === "running") connection.retryNow();
    else if (state === "stopped") connection.stop();
  });
  void connection.start();
  return {
    get isOpen() {
      return connection.status.current.state === "open";
    },
    call: api.call,
    onOpen: (listener) => {
      connection.status.subscribe(({ state }) => {
        if (state === "open") listener();
      });
    },
  };
}

/** What a log line may say of a failed call: its code. A message could hold an address or a title. */
export const failureCode = (error: unknown): string => (isBridgeError(error) ? error.code : "unexpected error");
