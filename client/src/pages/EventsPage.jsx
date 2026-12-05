import { useEffect, useState } from 'react';
import api from '../api/client';
import { useAuth } from '../context/authStore';
import { Calendar, MapPin, Plus, Users } from 'lucide-react';

export default function EventsPage({ onSelectEvent }) {
  const { user } = useAuth();
  const [events, setEvents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [showCreate, setShowCreate] = useState(false);
  const [form, setForm] = useState({
    title: '',
    venue: '',
    startsAt: '',
    totalSeats: 20,
    price: 500,
  });

  const fetchEvents = async () => {
    try {
      const { data } = await api.get('/events');
      setEvents(data);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchEvents();
  }, []);

  const handleCreate = async (e) => {
    e.preventDefault();
    await api.post('/events', {
      ...form,
      startsAt: new Date(form.startsAt).toISOString(),
      totalSeats: Number(form.totalSeats),
      price: Number(form.price),
    });
    setForm({ title: '', venue: '', startsAt: '', totalSeats: 20, price: 500 });
    setShowCreate(false);
    fetchEvents();
  };

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <div>
          <h2 className="text-2xl font-bold">Upcoming Events</h2>
          <p className="text-sm text-slate-400">Select an event to view live seat availability</p>
        </div>
        {user?.role === 'Admin' && (
          <button
            onClick={() => setShowCreate(!showCreate)}
            className="flex items-center gap-2 px-4 py-2 rounded-lg bg-indigo-600 hover:bg-indigo-500 text-sm font-medium cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            {showCreate ? 'Close' : 'Create Event'}
          </button>
        )}
      </div>

      {showCreate && (
        <form
          onSubmit={handleCreate}
          className="mb-8 p-6 bg-slate-900 border border-slate-800 rounded-xl grid grid-cols-1 md:grid-cols-2 gap-4"
        >
          <input
            required
            placeholder="Event Title (e.g. Coldplay Live)"
            value={form.title}
            onChange={(e) => setForm({ ...form, title: e.target.value })}
            className="px-3.5 py-2.5 rounded-lg bg-slate-800 border border-slate-700"
          />
          <input
            required
            placeholder="Venue (e.g. DY Patil Stadium)"
            value={form.venue}
            onChange={(e) => setForm({ ...form, venue: e.target.value })}
            className="px-3.5 py-2.5 rounded-lg bg-slate-800 border border-slate-700"
          />
          <input
            type="datetime-local"
            required
            value={form.startsAt}
            onChange={(e) => setForm({ ...form, startsAt: e.target.value })}
            className="px-3.5 py-2.5 rounded-lg bg-slate-800 border border-slate-700"
          />
          <div className="flex gap-3">
            <input
              type="number"
              min="1"
              max="100"
              required
              placeholder="Seats"
              value={form.totalSeats}
              onChange={(e) => setForm({ ...form, totalSeats: e.target.value })}
              className="w-1/2 px-3.5 py-2.5 rounded-lg bg-slate-800 border border-slate-700"
            />
            <input
              type="number"
              min="0"
              required
              placeholder="Price (₹)"
              value={form.price}
              onChange={(e) => setForm({ ...form, price: e.target.value })}
              className="w-1/2 px-3.5 py-2.5 rounded-lg bg-slate-800 border border-slate-700"
            />
          </div>
          <button
            type="submit"
            className="md:col-span-2 py-2.5 rounded-lg bg-emerald-600 hover:bg-emerald-500 font-medium cursor-pointer"
          >
            Publish Event & Generate Seats
          </button>
        </form>
      )}

      {loading ? (
        <p className="text-slate-400">Loading events...</p>
      ) : events.length === 0 ? (
        <div className="p-8 text-center bg-slate-900 border border-slate-800 rounded-xl text-slate-400">
          No events yet. {user?.role === 'Admin' ? 'Click "Create Event" to add one!' : 'Ask an Admin to create an event.'}
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
          {events.map((ev) => (
            <div
              key={ev.id}
              onClick={() => onSelectEvent(ev.id)}
              className="p-5 bg-slate-900 border border-slate-800 hover:border-indigo-500/60 rounded-xl transition cursor-pointer flex flex-col justify-between"
            >
              <div>
                <div className="flex justify-between items-start gap-2 mb-3">
                  <h3 className="text-lg font-semibold text-white">{ev.title}</h3>
                  <span className="px-2.5 py-1 text-xs font-semibold rounded-full bg-indigo-500/15 text-indigo-300">
                    ₹{ev.price}
                  </span>
                </div>
                <div className="space-y-1.5 text-sm text-slate-400">
                  <p className="flex items-center gap-2">
                    <MapPin className="w-4 h-4 text-slate-500" /> {ev.venue}
                  </p>
                  <p className="flex items-center gap-2">
                    <Calendar className="w-4 h-4 text-slate-500" />{' '}
                    {new Date(ev.startsAt).toLocaleString()}
                  </p>
                </div>
              </div>

              <div className="mt-5 pt-4 border-t border-slate-800 flex items-center justify-between text-sm">
                <span className="flex items-center gap-1.5 text-emerald-400 font-medium">
                  <Users className="w-4 h-4" />
                  {ev.availableSeats} / {ev.totalSeats} available
                </span>
                <span className="text-indigo-400 font-medium">View Seats →</span>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}