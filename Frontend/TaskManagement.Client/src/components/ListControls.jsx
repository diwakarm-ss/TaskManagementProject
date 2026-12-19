export function RequestState({ result, empty, children }) {
  if (result.loading) {
    return <p role="status">Loading...</p>;
  }

  if (result.error) {
    return (
      <p role="alert" className="text-danger">
        {result.error}
      </p>
    );
  }

  if (empty) {
    return <p>No matching results.</p>;
  }

  return children;
}

export function Pagination({ data, page, setPage }) {
  if (!data?.totalPages) {
    return null;
  }

  return (
    <nav
      aria-label="Pagination"
      className="d-flex gap-3 align-items-center mt-3"
    >
      <button
        className="btn btn-outline-secondary"
        disabled={page <= 1}
        onClick={() => setPage(page - 1)}
      >
        Previous
      </button>

      <span>
        Page {page} of {data.totalPages} ({data.totalCount} results)
      </span>

      <button
        className="btn btn-outline-secondary"
        disabled={page >= data.totalPages}
        onClick={() => setPage(page + 1)}
      >
        Next
      </button>
    </nav>
  );
}