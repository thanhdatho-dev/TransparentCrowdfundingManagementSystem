import { useRef, useState } from "react";
import { Link } from "react-router-dom";
import { useAccount, useConnect, useDisconnect, useChainId, useSwitchChain } from "wagmi";
import { Wallet, SignOut, CaretDown, User, SquaresFour, Warning, Plugs, Coins, Globe, Check } from "@phosphor-icons/react";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { Button } from "@/components/ui/Button";
import { Modal } from "@/components/ui/Modal";
import { Avatar } from "@/components/ui/Identity";
import { useClickOutside } from "@/hooks/useClickOutside";
import { useUsdtBalance } from "@/hooks/useUsdtBalance";
import { CHAIN_ID, CHAIN_NAME, SUPPORTED_CHAIN_IDS, chainNameFor } from "@/lib/constants";
import { shortAddress, usdt } from "@/lib/format";
import { errorMessage } from "@/lib/api";
import { normalizeWalletError } from "@/hooks/useTxRunner";

export function ConnectButton() {
  const { address, isConnected } = useAccount();
  const chainId = useChainId();
  const { connectors, connectAsync, isPending } = useConnect();
  const { disconnect } = useDisconnect();
  const { switchChainAsync } = useSwitchChain();
  const { status, signIn, signingIn, signOut } = useAuth();
  // Both testnets are supported; show the balance for whichever the wallet is on.
  const onSupportedChain = SUPPORTED_CHAIN_IDS.includes(chainId);
  const { balance } = useUsdtBalance(address, onSupportedChain ? chainId : CHAIN_ID);
  const toast = useToast();

  const [pickerOpen, setPickerOpen] = useState(false);
  const [menuOpen, setMenuOpen] = useState(false);
  const menuRef = useRef<HTMLDivElement>(null);
  useClickOutside(menuRef, () => setMenuOpen(false), menuOpen);

  // The app serves both Sepolia and Amoy; only an entirely unsupported network is "wrong".
  const wrongChain = isConnected && !onSupportedChain;

  const handleConnect = async (connectorId: string) => {
    const connector = connectors.find((c) => c.id === connectorId);
    if (!connector) return;
    try {
      await connectAsync({ connector });
      setPickerOpen(false);
    } catch (err) {
      toast.error("Không thể kết nối", normalizeWalletError(err));
    }
  };

  const handleSignIn = async () => {
    try {
      await signIn();
      toast.success("Đã đăng nhập", "Ví của bạn đã được xác minh cho phiên này.");
    } catch (err) {
      toast.error("Đăng nhập thất bại", errorMessage(err));
    }
  };

  // 1) Disconnected
  if (!isConnected) {
    return (
      <>
        <Button size="sm" onClick={() => setPickerOpen(true)}>
          <Wallet size={17} weight="bold" /> Kết nối ví
        </Button>
        <Modal open={pickerOpen} onClose={() => setPickerOpen(false)} title="Kết nối ví">
          <p className="mb-4 text-sm text-muted">
            Cairn chạy trên {CHAIN_NAME}. Ví của bạn chính là danh tính của bạn. Bạn đăng nhập bằng
            một chữ ký miễn phí, không cần mật khẩu.
          </p>
          <div className="flex flex-col gap-2">
            {connectors.length === 0 && (
              <p className="rounded-xl bg-surface-2 p-4 text-sm text-muted">
                Không phát hiện ví nào. Cài đặt MetaMask hoặc một ví trình duyệt khác để tiếp tục.
              </p>
            )}
            {connectors.map((c) => (
              <button
                key={c.id}
                onClick={() => handleConnect(c.id)}
                disabled={isPending}
                className="flex items-center gap-3 rounded-xl border border-line bg-surface p-3.5 text-left transition-colors hover:bg-surface-2 disabled:opacity-60"
              >
                {c.icon ? (
                  <img src={c.icon} alt="" className="size-7 rounded-md" />
                ) : (
                  <span className="grid size-7 place-items-center rounded-md bg-accent-soft text-accent-soft-fg">
                    <Plugs size={16} weight="bold" />
                  </span>
                )}
                <span className="text-sm font-medium text-fg">{c.name}</span>
              </button>
            ))}
          </div>
        </Modal>
      </>
    );
  }

  // 2) Connected, wrong network
  if (wrongChain) {
    return (
      <Button
        size="sm"
        variant="danger"
        onClick={() => switchChainAsync({ chainId: CHAIN_ID }).catch(() => {})}
      >
        <Warning size={17} weight="fill" /> Chuyển sang mạng lưới được hỗ trợ
      </Button>
    );
  }

  // 3 & 4) Connected. A single account button opens a dropdown — disconnect is always an
  // explicit menu choice, never an accidental click on the address. When not signed in, the
  // prominent "Sign in" action sits alongside it.
  const authenticated = status === "authenticated";
  const disconnectWallet = () => {
    setMenuOpen(false);
    if (authenticated) void signOut();
    disconnect();
  };

  // Switch the wallet between the supported testnets straight from the menu — the active
  // chain drives which network's USDT balance and contracts the UI talks to.
  const handleSwitch = async (id: number) => {
    if (id === chainId) return;
    try {
      await switchChainAsync({ chainId: id });
    } catch (err) {
      toast.error("Không thể chuyển mạng", normalizeWalletError(err));
    }
  };

  return (
    <div className="flex items-center gap-2">
      {!authenticated && (
        <Button size="sm" loading={signingIn} onClick={handleSignIn}>
          Đăng nhập
        </Button>
      )}

      <div className="relative" ref={menuRef}>
        <button
          onClick={() => setMenuOpen((o) => !o)}
          className="inline-flex items-center gap-2 rounded-xl border border-line bg-surface py-1.5 pl-1.5 pr-2.5 transition-colors hover:bg-surface-2"
          aria-haspopup="menu"
          aria-expanded={menuOpen}
          title="Tài khoản"
        >
          <Avatar address={address} size={26} />
          <span className="font-mono text-sm text-fg">{shortAddress(address, 4, 4)}</span>
          <CaretDown size={13} weight="bold" className="text-faint" />
        </button>

        {menuOpen && (
          <div
            role="menu"
            className="absolute right-0 z-50 mt-2 w-56 overflow-hidden rounded-2xl border border-line bg-surface p-1.5 shadow-xl shadow-black/10"
          >
            {/* The connected wallet's MockUSDT balance — what it can donate with. */}
            <div className="flex items-center justify-between gap-2 rounded-xl px-3 py-2">
              <span className="inline-flex items-center gap-1.5 text-xs text-muted">
                <Coins size={15} weight="bold" /> Số dư
              </span>
              <span className="font-mono text-sm font-medium text-fg tnum">
                {balance != null ? usdt(balance) : "…"}
              </span>
            </div>
            <div className="my-1.5 h-px bg-line" />
            {/* Network switcher — flip the wallet between supported testnets in place. */}
            <div className="px-3 pb-1 pt-1 text-[11px] font-medium uppercase tracking-wide text-faint">
              Mạng lưới
            </div>
            {SUPPORTED_CHAIN_IDS.map((id) => {
              const active = id === chainId;
              return (
                <button
                  key={id}
                  role="menuitemradio"
                  aria-checked={active}
                  onClick={() => handleSwitch(id)}
                  className="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-sm text-fg transition-colors hover:bg-surface-2"
                >
                  <Globe size={17} weight="bold" className={active ? "text-accent-text" : "text-muted"} />
                  <span className="flex-1 text-left">{chainNameFor(id)}</span>
                  {active && <Check size={15} weight="bold" className="text-accent-text" />}
                </button>
              );
            })}
            <div className="my-1.5 h-px bg-line" />
            {authenticated ? (
              <>
                <MenuItem to={`/users/${address}`} icon={User} onClick={() => setMenuOpen(false)}>
                  Hồ sơ
                </MenuItem>
                <MenuItem to="/creator" icon={SquaresFour} onClick={() => setMenuOpen(false)}>
                  Chiến dịch của tôi
                </MenuItem>
              </>
            ) : (
              <div className="px-3 py-2 text-xs text-muted">
                Đã kết nối. Đăng nhập để xác minh ví của bạn cho phiên này.
              </div>
            )}
            <div className="my-1.5 h-px bg-line" />
            <button
              role="menuitem"
              onClick={disconnectWallet}
              className="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-sm text-muted transition-colors hover:bg-surface-2 hover:text-danger"
            >
              <SignOut size={17} weight="bold" /> Ngắt kết nối ví
            </button>
          </div>
        )}
      </div>
    </div>
  );
}

function MenuItem({
  to,
  icon: Icon,
  children,
  onClick,
}: {
  to: string;
  icon: typeof User;
  children: React.ReactNode;
  onClick: () => void;
}) {
  return (
    <Link
      to={to}
      role="menuitem"
      onClick={onClick}
      className="flex items-center gap-2.5 rounded-xl px-3 py-2 text-sm text-fg transition-colors hover:bg-surface-2"
    >
      <Icon size={17} weight="bold" className="text-muted" />
      {children}
    </Link>
  );
}
