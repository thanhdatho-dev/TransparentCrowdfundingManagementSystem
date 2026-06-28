import { useConnect, useDisconnect } from "wagmi";
import { Wallet, SignOut } from "@phosphor-icons/react";
import { useAuth } from "@/auth/AuthProvider";
import { Button } from "@/components/ui/Button";
import { shortAddress } from "@/lib/format";

export function ConnectButton() {
  const { connectors, connect, isPending } = useConnect();
  const { disconnect } = useDisconnect();
  const { isConnected, address, status, signIn, signOut, signingIn } = useAuth();

  // Not connected → connect an injected wallet.
  if (!isConnected) {
    const injected = connectors[0];
    return (
      <Button onClick={() => injected && connect({ connector: injected })} loading={isPending}>
        <Wallet className="size-4" />
        Kết nối ví
      </Button>
    );
  }

  // Connected but no session → prompt to sign the SIWE message.
  if (status !== "authenticated") {
    return (
      <div className="flex items-center gap-2">
        <span className="hidden font-mono text-sm text-muted sm:inline">
          {shortAddress(address)}
        </span>
        <Button onClick={() => void signIn()} loading={signingIn}>
          Đăng nhập
        </Button>
        <Button variant="ghost" size="sm" onClick={() => disconnect()} aria-label="Ngắt kết nối">
          <SignOut className="size-4" />
        </Button>
      </div>
    );
  }

  // Authenticated.
  return (
    <div className="flex items-center gap-2">
      <span className="hidden rounded-full bg-surface-2 px-3 py-1.5 font-mono text-sm text-fg sm:inline">
        {shortAddress(address)}
      </span>
      <Button
        variant="secondary"
        size="sm"
        onClick={() => {
          void signOut();
          disconnect();
        }}
      >
        <SignOut className="size-4" />
        Đăng xuất
      </Button>
    </div>
  );
}
