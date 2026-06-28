import { Link } from "react-router-dom";
import { ArrowRight } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { CATEGORY_ICON } from "@/components/campaign/badges";
import { useCategories } from "@/hooks/queries";
import { CATEGORIES } from "@/lib/constants";
import { Skeleton } from "@/components/ui/Skeleton";

export function Categories() {
  const { data, isLoading } = useCategories();
  const countOf = (code: string) => data?.find((c) => c.code === code)?.count ?? 0;

  return (
    <Container className="py-12 sm:py-16">
      <header className="max-w-2xl">
        <h1 className="text-3xl font-semibold tracking-tight text-fg sm:text-4xl">
          Tìm một mục đích để ủng hộ
        </h1>
        <p className="mt-3 text-lg leading-relaxed text-muted">
          Năm danh mục, mọi chiến dịch đều được xác minh trước khi lên chain. Hãy chọn nơi bạn muốn
          gửi gắm sự ủng hộ của mình.
        </p>
      </header>

      <div className="mt-10 grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {CATEGORIES.map((cat) => {
          const Icon = CATEGORY_ICON[cat.code];
          const count = countOf(cat.code);
          return (
            <Link
              key={cat.code}
              to={`/explore?category=${cat.code}`}
              className="group flex flex-col rounded-2xl border border-line bg-surface p-6 transition-[transform,border-color,box-shadow] duration-200 hover:-translate-y-1 hover:border-line-strong hover:shadow-lg hover:shadow-black/5"
            >
              <div className="mb-5 grid size-12 place-items-center rounded-2xl bg-accent-soft text-accent-soft-fg">
                {Icon && <Icon size={24} weight="duotone" />}
              </div>
              <h2 className="text-lg font-semibold tracking-tight text-fg">{cat.label}</h2>
              <p className="mt-1.5 flex-1 text-sm leading-relaxed text-muted">{cat.blurb}</p>
              <div className="mt-5 flex items-center justify-between border-t border-line pt-4">
                <span className="text-sm text-muted">
                  {isLoading ? (
                    <Skeleton className="h-4 w-20" />
                  ) : (
                    <>
                      <span className="font-mono font-medium text-fg tnum">{count}</span>{" "}
                      {count === 1 ? "chiến dịch" : "chiến dịch"}
                    </>
                  )}
                </span>
                <ArrowRight
                  size={18}
                  weight="bold"
                  className="text-faint transition-transform group-hover:translate-x-0.5 group-hover:text-accent-text"
                />
              </div>
            </Link>
          );
        })}
      </div>
    </Container>
  );
}
