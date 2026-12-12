import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateFr } from '../../fields'
import DataTable from '../../components/DataTable'
import FilterField from '../../components/FilterField'
import { roleLabel } from '../../roles'
import Loading from '../../components/Loading'

const ROLE_TONE = { Admin: 't-bad', Manager: 't-progress', User: 't-closed' }

/** Administration → Utilisateurs et rôles (ADM-10 à ADM-13) : membres des groupes AD de rôle. */
export default function Users() {
  const [data, setData] = useState(null)
  const [q, setQ] = useState('')
  const [role, setRole] = useState('')
  const [error, setError] = useState('')
  const load = () => api.admin.users({ ...(q && { q }), ...(role && { role }) }).then(d => { setData(d); setError('') }).catch(e => setError(e.message))
  useEffect(() => { load() }, [role])

  return (
    <>
      <h1 className="page-title">Users and roles</h1>
      <p className="page-sub">The members of the AD role groups, read from the directory: the platform stores no account, only the date of the last sign-in (13 months).</p>
      {error && <div className="error" role="alert">{error}</div>}
      {data && (
        <div className="card gap-below">
          <h3 className="card-title">AD groups → roles</h3>
          <ul className="plain-list">{data.mapping.map(m => (
            <li key={m.role}><span className={'badge ' + ROLE_TONE[m.role]}>{roleLabel(m.role)}</span> <span className="mono">{m.group ?? '—'}</span></li>))}
          </ul>
          <p className="muted small gap-above-sm">Set in the API configuration (<code>Ldap:Groups</code>); perimeter assignments are made in <Link to="/admin/perimeters">Perimeters</Link>.</p>
        </div>
      )}
      {data?.withoutAccess.length > 0 && (
        <div className="notice warn" role="status">
          <b>{data.withoutAccess.length} “no access” assignment(s)</b>: these accounts are in no role group and cannot sign in.
          <ul className="plain-list access-missing">{data.withoutAccess.map(o => (
            <li key={o.id}>{o.principalDisplayName} <span className="muted mono">{o.principalId}</span> — {roleLabel(o.role)} of {o.perimeter}</li>))}</ul>
        </div>
      )}
      <div className="registry-toolbar" role="search" aria-label="Filter users">
        <FilterField label="Search for a user" width={260}>
          <input type="search" placeholder="Name or account" value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && load()} />
        </FilterField>
        <FilterField label="Role" width={180}>
          <select value={role} onChange={e => setRole(e.target.value)}>
            <option value="">All roles</option>{['Admin', 'Manager', 'User'].map(r => <option key={r} value={r}>{roleLabel(r)}</option>)}
          </select>
        </FilterField>
        {data && <span className="muted small registry-count">{data.users.length} user(s)</span>}
      </div>
      {!data && !error && <Loading label="Reading the directory…" lines={5} />}
      {data && (
        <DataTable rows={data.users} rowKey={u => u.username} empty="No user matches." columns={[
          { h: 'User', v: u => <><b>{u.displayName}</b><div className="muted small mono">{u.username}</div></> },
          { h: 'AD role', cell: 'status', v: u => <span className={'badge ' + ROLE_TONE[u.role]}>{roleLabel(u.role)}</span> },
          { h: 'Role per perimeter', className: 'small', cell: 'wide', v: u => u.perimeters === null ? 'All (global scope)'
            : u.perimeters.map(p => <div key={p.id}><b>{p.name}</b>: {roleLabel(p.role)}{p.via.length > 0 && <span className="muted"> ({p.via.join(', ')})</span>}</div>) },
          { h: 'Last sign-in', className: 'small', cell: 'wide',
            v: u => u.lastLoginAt ? dateFr(u.lastLoginAt) : <span className="muted">Never signed in (or more than 13 months ago)</span> },
        ]} />
      )}
    </>
  )
}
