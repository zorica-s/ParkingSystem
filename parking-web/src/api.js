// Small helper for calling Parking.Api.
// It adds the login token to every request and turns errors into readable messages.

export async function apiRequest(path, method = 'GET', body = null) {
  const headers = { 'Content-Type': 'application/json' }

  const savedUser = localStorage.getItem('user')
  if (savedUser) {
    headers['Authorization'] = 'Bearer ' + JSON.parse(savedUser).token
  }

  const response = await fetch('/api' + path, {
    method,
    headers,
    body: body ? JSON.stringify(body) : null,
  })

  // The login token expired (or is invalid): log out and go to the login page.
  if (response.status === 401 && savedUser) {
    localStorage.removeItem('user')
    window.location.href = '/login'
    return null
  }

  if (!response.ok) {
    throw new Error(await readError(response))
  }

  const text = await response.text()
  return text ? JSON.parse(text) : null
}

async function readError(response) {
  const text = await response.text()
  try {
    const data = JSON.parse(text)
    // Validation errors from ASP.NET Core: { errors: { Field: ["message"] } }
    if (data.errors) {
      return Object.values(data.errors).flat().join(' ')
    }
    return data.title || text
  } catch {
    return text || 'Something went wrong (' + response.status + ').'
  }
}
