export function Field({ label, options, multiline, ...props }) {
  return (
    <label className="form-label">
      {label}
      {options ? (
        <select className="form-select" {...props}>
          {options.map(([value, name]) => <option key={value} value={value}>{name}</option>)}
        </select>
      ) : multiline ? (
        <textarea className="form-control" {...props} />
      ) : (
        <input className="form-control" {...props} />
      )}
    </label>
  );
}

export default function RecordForm({ heading, pending, error, onSubmit, onCancel, children }) {
  return (
    <form className="card p-3 my-3" onSubmit={onSubmit}>
      <h2 className="h5">{heading}</h2>
      <fieldset disabled={pending} className="d-flex flex-wrap gap-3 align-items-end">
        {children}
        <div className="d-flex gap-2 mb-2">
          <button className="btn btn-primary" type="submit">{pending ? "Saving..." : "Save"}</button>
          <button className="btn btn-secondary" type="button" onClick={onCancel}>Cancel</button>
        </div>
      </fieldset>
      {error && <p role="alert" className="text-danger mb-0">{error}</p>}
    </form>
  );
}
